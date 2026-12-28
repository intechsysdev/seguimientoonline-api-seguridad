using Microsoft.AspNetCore.Http.Features;
using Seguridad.Service.Asistente;
using System.Collections.Concurrent;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Seguridad.API.Controllers
{
    /// <summary>
    /// Lo común a los chats del asistente (portal y app): validación de la
    /// conversación, límite de preguntas por usuario y transmisión de la respuesta
    /// como flujo de eventos (text/event-stream).
    /// </summary>
    internal static class AsistenteChat
    {
        public const int MaximoMensajes = 40;

        /// <summary>Las preguntas de datos son cortas; los textos largos pegados suelen ser código o intentos de cambiar las reglas.</summary>
        public const int MaximoCaracteresUsuario = 1000;
        private const int MaximoCaracteresAsistente = 30000;

        /// <summary>Tope por usuario: cada pregunta cuesta, y un bucle en el cliente no debe vaciar el saldo.</summary>
        private const int PreguntasPorVentana = 20;
        private static readonly TimeSpan Ventana = TimeSpan.FromMinutes(5);
        private static readonly ConcurrentDictionary<string, Queue<DateTime>> Uso = new();

        private static readonly JsonSerializerOptions JsonEventos = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        public static List<AsistenteMensaje> Validar(IEnumerable<AsistenteMensajeDto>? recibidos)
        {
            var mensajes = (recibidos ?? Enumerable.Empty<AsistenteMensajeDto>())
                .Where(m => !string.IsNullOrWhiteSpace(m.Contenido))
                .Select(m => new AsistenteMensaje(
                    string.Equals(m.Rol, "assistant", StringComparison.OrdinalIgnoreCase) ? "assistant" : "user",
                    m.Contenido!.Trim()))
                // La conversación debe empezar con un mensaje del usuario.
                .SkipWhile(m => m.Rol == "assistant")
                .ToList();

            if (mensajes.Count == 0 || mensajes[^1].Rol != "user")
                throw new AsistenteException("Escribe una pregunta.");
            if (mensajes.Count > MaximoMensajes)
                throw new AsistenteException("La conversación es muy larga. Empieza una nueva.");
            if (mensajes.Any(m => m.Contenido.Length > (m.Rol == "user" ? MaximoCaracteresUsuario : MaximoCaracteresAsistente)))
                throw new AsistenteException($"El mensaje es muy largo (máximo {MaximoCaracteresUsuario} caracteres).");

            return mensajes;
        }

        public static bool Permitir(string clave)
        {
            DateTime ahora = DateTime.UtcNow;
            Queue<DateTime> marcas = Uso.GetOrAdd(clave, _ => new Queue<DateTime>());
            lock (marcas)
            {
                while (marcas.Count > 0 && ahora - marcas.Peek() > Ventana) marcas.Dequeue();
                if (marcas.Count >= PreguntasPorVentana) return false;
                marcas.Enqueue(ahora);
                return true;
            }
        }

        /// <summary>Error previo al flujo: JSON { Mensaje } con su código HTTP.</summary>
        public static async Task ResponderErrorAsync(HttpResponse response, AsistenteException ex, CancellationToken cancellationToken)
        {
            response.StatusCode = ex.Codigo;
            await response.WriteAsJsonAsync(new { Mensaje = ex.Message }, cancellationToken);
        }

        /// <summary>
        /// Responde el último mensaje como flujo de eventos: "texto", "herramienta",
        /// "aviso", "error" y "fin".
        /// </summary>
        public static async Task TransmitirAsync(
            HttpContext http, IAsistenteService asistente, AsistenteConfig config,
            IReadOnlyList<AsistenteMensaje> historial, ILogger logger, CancellationToken cancellationToken)
        {
            HttpResponse response = http.Response;
            response.StatusCode = StatusCodes.Status200OK;
            response.ContentType = "text/event-stream; charset=utf-8";
            response.Headers.CacheControl = "no-cache, no-store";
            // Que ni IIS ni un proxy intermedio acumulen la respuesta antes de entregarla.
            response.Headers["X-Accel-Buffering"] = "no";
            http.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();

            // Las consultas a EVA pueden correr en paralelo y cada una avisa al cliente.
            var turno = new SemaphoreSlim(1, 1);
            async Task Emitir(string tipo, object datos)
            {
                await turno.WaitAsync(cancellationToken);
                try
                {
                    await response.WriteAsync($"event: {tipo}\ndata: {JsonSerializer.Serialize(datos, JsonEventos)}\n\n", cancellationToken);
                    await response.Body.FlushAsync(cancellationToken);
                }
                finally
                {
                    turno.Release();
                }
            }

            try
            {
                await asistente.ResponderAsync(
                    config, historial,
                    evento => Emitir(evento.Tipo, new { evento.Texto, evento.Herramienta }),
                    cancellationToken);
                await Emitir("fin", new { });
            }
            catch (OperationCanceledException)
            {
                // El usuario cerró el chat o pulsó detener: no hay a quién responder.
            }
            catch (AsistenteException ex)
            {
                await Emitir("error", new { Texto = ex.Message });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Asistente: error no controlado ({Compania})", config.Compania);
                await Emitir("error", new { Texto = "Ocurrió un error al generar la respuesta. Intenta de nuevo." });
            }
        }
    }
}
