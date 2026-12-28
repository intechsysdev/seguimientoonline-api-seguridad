using Microsoft.Extensions.Logging;
using Seguridad.Service.Queries;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Seguridad.Service.MobiControl
{
    /// <summary>Error con un mensaje que se le puede mostrar al usuario.</summary>
    public class MobiControlException : Exception
    {
        public int Codigo { get; }

        public MobiControlException(string mensaje, int codigo = 502, Exception? causa = null) : base(mensaje, causa)
        {
            Codigo = codigo;
        }
    }

    /// <summary>
    /// Llamadas a MobiControl (SOTI) desde el servidor. MobiControl no expone CORS,
    /// así que el portal no puede llamarlo desde el navegador; además así el usuario,
    /// la clave y la APIKey ("MobiControl" en ApplicationConfig) no salen de aquí.
    ///
    /// Reemplaza a Helpers/Mobicontrol/DevicesHelper.cs del MVC: mismas rutas y
    /// mismos filtros. De cada respuesta solo se entregan los campos que usa el portal.
    /// </summary>
    public class MobiControlService
    {
        private const string NombreConfig = "MobiControl";
        private const int MaximoDispositivos = 500;

        private static readonly string[] CamposDispositivo =
            { "DeviceId", "DeviceName", "IsAgentOnline", "LastAgentConnectTime", "NetworkRSSI", "BatteryStatus" };
        private static readonly string[] CamposUltimaUbicacion =
            { "DeviceId", "Latitude", "Longitude", "CollectionTimestamp" };
        private static readonly string[] CamposRecorrido =
            { "DeviceId", "Latitude", "Longitude", "Altitude", "Speed", "Heading", "Timestamp" };

        private static readonly HttpClient Http = new(new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        })
        {
            Timeout = TimeSpan.FromSeconds(60),
        };

        /// <summary>URL y token vigentes. Se comparten entre peticiones para no pedir un token por llamada.</summary>
        private sealed record Sesion(string UrlBase, string Token, DateTime Vence);

        private static readonly SemaphoreSlim Turno = new(1, 1);
        private static Sesion? _sesion;

        private readonly IApplicationConfigQueries _config;
        private readonly ILogger _logger;

        public MobiControlService(IApplicationConfigQueries config, ILogger logger)
        {
            _config = config;
            _logger = logger;
        }

        /// <summary>Confirma que hay configuración y que MobiControl entrega token.</summary>
        public Task VerificarAsync(CancellationToken ct) => SesionAsync(null, ct);

        /// <summary>Dispositivos por nombre; el nombre es el código del vendedor.</summary>
        public async Task<List<Dictionary<string, JsonElement>>> DispositivosAsync(
            IEnumerable<string?>? nombres, CancellationToken ct)
        {
            List<string> codigos = (nombres ?? Enumerable.Empty<string?>())
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Select(n => n!.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (codigos.Count == 0) return new();
            if (codigos.Count > MaximoDispositivos)
                throw new MobiControlException($"Son demasiados vendedores (máximo {MaximoDispositivos}).", 400);
            // La coma y los dos puntos son la sintaxis del filtro de MobiControl.
            if (codigos.Any(c => c.Length > 50 || c.IndexOfAny(new[] { ',', ':' }) >= 0))
                throw new MobiControlException("Hay un código de vendedor no válido.", 400);

            // Igual que el MVC: uno solo va sin coma; varios llevan coma después de cada uno.
            string filtro = codigos.Count == 1
                ? $"DeviceName%3A{Uri.EscapeDataString(codigos[0])}"
                : string.Concat(codigos.Select(c => $"DeviceName%3A{Uri.EscapeDataString(c)}%2C"));

            string texto = await PedirAsync(
                HttpMethod.Get, $"api/devices?filter={filtro}&take={MaximoDispositivos}", null, "dispositivos", ct);
            return Lista(texto, CamposDispositivo);
        }

        /// <summary>Última posición conocida, o null si el equipo nunca ha reportado.</summary>
        public async Task<Dictionary<string, JsonElement>?> UltimaUbicacionAsync(string deviceId, CancellationToken ct)
        {
            string texto = await PedirAsync(
                HttpMethod.Get, $"api/devices/{IdValido(deviceId)}/lastKnownLocation", null, "última ubicación", ct);

            using JsonDocument? json = Leer(texto);
            return json?.RootElement.ValueKind == JsonValueKind.Object
                ? Recortar(json.RootElement, CamposUltimaUbicacion)
                : null;
        }

        /// <summary>Trazas GPS entre dos días (yyyy-MM-dd), en hora de Colombia como el MVC.</summary>
        public async Task<List<Dictionary<string, JsonElement>>> RecorridoAsync(
            string deviceId, string? desde, string? hasta, CancellationToken ct)
        {
            string inicio = FechaValida(desde);
            string fin = FechaValida(hasta);

            string texto = await PedirAsync(
                HttpMethod.Get,
                $"api/devices/{IdValido(deviceId)}/collectedData?startDate={inicio}T00:00:00-05:00&endDate={fin}T23:59:59-05:00&builtInDataType=Location",
                null, "recorrido", ct);
            return Lista(texto, CamposRecorrido);
        }

        /// <summary>Pide al equipo que reporte su posición.</summary>
        public Task LocalizarAsync(string deviceId, CancellationToken ct) =>
            PedirAsync(HttpMethod.Post, $"api/devices/{IdValido(deviceId)}/actions", "{\"Action\":\"Locate\"}", "localizar", ct);

        private async Task<string> PedirAsync(
            HttpMethod metodo, string ruta, string? cuerpo, string operacion, CancellationToken ct)
        {
            Sesion sesion = await SesionAsync(null, ct);
            var (estado, texto) = await EnviarAsync(sesion);

            // Token revocado antes de tiempo: se pide otro y se intenta una vez más.
            if (estado == HttpStatusCode.Unauthorized)
            {
                sesion = await SesionAsync(sesion, ct);
                (estado, texto) = await EnviarAsync(sesion);
            }

            if ((int)estado is >= 200 and < 300) return texto;

            _logger.LogWarning("MobiControl: {Operacion} respondió {Estado}", operacion, (int)estado);
            // Nunca se reenvía el 401 de MobiControl: el portal lo tomaría como su propia sesión vencida.
            throw estado == HttpStatusCode.NotFound
                ? new MobiControlException("MobiControl no encontró el dispositivo.", 404)
                : new MobiControlException($"MobiControl respondió con un error ({(int)estado}).");

            Task<(HttpStatusCode, string)> EnviarAsync(Sesion s)
            {
                var peticion = new HttpRequestMessage(metodo, s.UrlBase + ruta);
                peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", s.Token);
                peticion.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                if (cuerpo != null) peticion.Content = new StringContent(cuerpo, Encoding.UTF8, "application/json");
                return TransmitirAsync(peticion, operacion, ct);
            }
        }

        /// <param name="rechazada">Sesión que MobiControl acaba de rechazar, para no reutilizarla.</param>
        private async Task<Sesion> SesionAsync(Sesion? rechazada, CancellationToken ct)
        {
            await Turno.WaitAsync(ct);
            try
            {
                if (_sesion != null && !ReferenceEquals(_sesion, rechazada) && _sesion.Vence > DateTime.UtcNow)
                    return _sesion;

                _sesion = null;
                return _sesion = await NuevaSesionAsync(ct);
            }
            finally
            {
                Turno.Release();
            }
        }

        private async Task<Sesion> NuevaSesionAsync(CancellationToken ct)
        {
            var config = await _config.GetValueByName(NombreConfig);
            if (config == null
                || !Uri.TryCreate(config.UrlApi?.Trim(), UriKind.Absolute, out _)
                || string.IsNullOrWhiteSpace(config.APIKeyApplicationsConfig))
                throw new MobiControlException("Falta la configuración de MobiControl.", 503);

            string urlBase = config.UrlApi!.Trim().TrimEnd('/') + "/";

            var peticion = new HttpRequestMessage(HttpMethod.Post, urlBase + "api/token")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = "password",
                    ["username"] = config.UserApplicationsConfigApi ?? "",
                    ["password"] = config.PwdApplicationsConfigAPI ?? "",
                }),
            };
            peticion.Headers.Authorization =
                new AuthenticationHeaderValue("Basic", config.APIKeyApplicationsConfig.Trim());

            var (estado, texto) = await TransmitirAsync(peticion, "token", ct);
            if ((int)estado is < 200 or >= 300)
            {
                // Sin el cuerpo: es la respuesta a unas credenciales.
                _logger.LogWarning("MobiControl: la petición de token respondió {Estado}", (int)estado);
                throw new MobiControlException("MobiControl no aceptó las credenciales configuradas.");
            }

            using JsonDocument? json = Leer(texto);
            if (json?.RootElement.ValueKind != JsonValueKind.Object
                || !json.RootElement.TryGetProperty("access_token", out JsonElement token)
                || token.ValueKind != JsonValueKind.String
                || string.IsNullOrEmpty(token.GetString()))
                throw new MobiControlException("MobiControl no devolvió un token.");

            int segundos = json.RootElement.TryGetProperty("expires_in", out JsonElement vence)
                && vence.ValueKind == JsonValueKind.Number && vence.TryGetInt32(out int valor) ? valor : 300;

            // Se renueva un minuto antes de que venza.
            return new Sesion(urlBase, token.GetString()!, DateTime.UtcNow.AddSeconds(Math.Max(segundos - 60, 0)));
        }

        private async Task<(HttpStatusCode, string)> TransmitirAsync(
            HttpRequestMessage peticion, string operacion, CancellationToken ct)
        {
            using (peticion)
            {
                try
                {
                    using HttpResponseMessage respuesta = await Http.SendAsync(peticion, ct);
                    return (respuesta.StatusCode, await respuesta.Content.ReadAsStringAsync(ct));
                }
                catch (HttpRequestException ex)
                {
                    _logger.LogError(ex, "MobiControl: sin conexión ({Operacion})", operacion);
                    throw new MobiControlException("El servidor no pudo conectarse con MobiControl.", 502, ex);
                }
                catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
                {
                    _logger.LogError(ex, "MobiControl: tiempo agotado ({Operacion})", operacion);
                    throw new MobiControlException("MobiControl tardó demasiado en responder.", 504, ex);
                }
            }
        }

        private static JsonDocument? Leer(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return null;
            try
            {
                return JsonDocument.Parse(texto);
            }
            catch (JsonException ex)
            {
                throw new MobiControlException("MobiControl devolvió una respuesta que no se pudo leer.", 502, ex);
            }
        }

        private static List<Dictionary<string, JsonElement>> Lista(string texto, string[] campos)
        {
            using JsonDocument? json = Leer(texto);
            if (json?.RootElement.ValueKind != JsonValueKind.Array) return new();
            return json.RootElement.EnumerateArray()
                .Where(e => e.ValueKind == JsonValueKind.Object)
                .Select(e => Recortar(e, campos))
                .ToList();
        }

        private static Dictionary<string, JsonElement> Recortar(JsonElement origen, string[] campos)
        {
            var salida = new Dictionary<string, JsonElement>(campos.Length);
            foreach (string campo in campos)
                if (origen.TryGetProperty(campo, out JsonElement valor)) salida[campo] = valor.Clone();
            return salida;
        }

        private static string IdValido(string? deviceId)
        {
            string id = deviceId?.Trim() ?? "";
            // "." y ".." cambiarían la ruta que se llama en MobiControl.
            bool valido = id.Length is > 0 and <= 128
                && id.All(c => char.IsAsciiLetterOrDigit(c) || "-_.:{}".Contains(c))
                && id.Any(char.IsAsciiLetterOrDigit);
            return valido
                ? Uri.EscapeDataString(id)
                : throw new MobiControlException("El identificador del dispositivo no es válido.", 400);
        }

        private static string FechaValida(string? fecha) =>
            DateOnly.TryParseExact(fecha, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly dia)
                ? dia.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : throw new MobiControlException("La fecha no es válida (se espera yyyy-MM-dd).", 400);
    }
}
