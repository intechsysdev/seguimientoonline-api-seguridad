using Seguridad.Service.Queries;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Seguridad.Service.Asistente
{
    /// <summary>
    /// Configuración del chat de la app EVA. Además de lo de <see cref="AsistenteConfig"/>
    /// trae el vendedor: el servicio limita todas las consultas a sus datos
    /// (ver <see cref="AsistenteAlcanceVendedor"/>).
    /// </summary>
    public class AsistenteAppConfig : AsistenteConfig
    {
        /// <summary>Código del vendedor (rusu_codusu) que inició sesión en la app.</summary>
        public required string CodigoVendedor { get; init; }
    }

    /// <summary>
    /// Arma la configuración del chat de la app. La app no tiene sesión en
    /// Seguridad: se identifica con las mismas credenciales Basic con las que llama
    /// al API de la compañía (EVAAPI, que sale de SERVIDOR en GetSettingsCompany).
    ///  - Esas credenciales eligen el ambiente: las de producción dan las variables
    ///    y el MCP de producción; las de pruebas, los de pruebas.
    ///  - El asistente debe estar activo para la compañía: ASISTENTEAPP = SI.
    ///  - CLAUDEAPIKEY y MCPAPIKEY son las mismas variables del chat del portal.
    /// Que el código del vendedor exista en EVA lo comprueba el servicio contra el
    /// MCP antes de responder.
    /// </summary>
    public class AsistenteAppConfigResolver
    {
        public const string ClaveAsistenteApp = "ASISTENTEAPP";

        private static readonly Regex CodigoValido = new("^[A-Za-z0-9_.-]{1,30}$", RegexOptions.Compiled);

        private readonly IApplicationConfigQueries _applicationConfigQueries;
        private readonly ITenantQueries _tenantQueries;

        public AsistenteAppConfigResolver(IApplicationConfigQueries applicationConfigQueries, ITenantQueries tenantQueries)
        {
            _applicationConfigQueries = applicationConfigQueries;
            _tenantQueries = tenantQueries;
        }

        public async Task<AsistenteAppConfig> ResolverAsync(string? compania, string? autorizacion, string? vendedor)
        {
            string codigo = (compania ?? string.Empty).Trim().ToUpperInvariant();
            if (!CodigoValido.IsMatch(codigo) || codigo.EndsWith("_TEST", StringComparison.Ordinal))
                throw new AsistenteException("Falta la compañía.");

            string codigoVendedor = (vendedor ?? string.Empty).Trim();
            if (!CodigoValido.IsMatch(codigoVendedor))
                throw new AsistenteException("Falta el código del vendedor.");

            byte[]? recibidas = CredencialesBasic(autorizacion);
            if (recibidas == null)
                throw new AsistenteException("Credenciales no válidas. Sincroniza e intenta de nuevo.", 401);

            foreach (bool esProduccion in new[] { true, false })
            {
                var variables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var fila in await _applicationConfigQueries.GetSettingsCompanyConPrivadas(codigo, esProduccion) ?? new())
                {
                    string nombre = (fila.ConfigName ?? string.Empty).Trim();
                    if (nombre.Length > 0 && !variables.ContainsKey(nombre))
                        variables[nombre] = (fila.Value ?? string.Empty).Trim();
                }

                // SERVIDOR = "https://host:puerto/api/v1/;usuario:clave". Las credenciales de la
                // app (EVAAPI) son base64 del segundo tramo, igual que en GetSettingsCompany.
                string[] servidor = (Opcional(variables, AsistenteConfigResolver.ClaveServidor) ?? string.Empty).Split(';');
                if (servidor.Length < 2) continue;

                byte[] esperadas = Encoding.UTF8.GetBytes(servidor[1]);
                if (!CryptographicOperations.FixedTimeEquals(recibidas, esperadas)) continue;

                if (!string.Equals(Opcional(variables, ClaveAsistenteApp), "SI", StringComparison.OrdinalIgnoreCase))
                    throw new AsistenteException($"El asistente no está activo para {codigo}.", 403);

                if (!Uri.TryCreate(servidor[0].Trim(), UriKind.Absolute, out Uri? apiCompania))
                    throw new AsistenteException($"La compañía {codigo} no tiene una URL de API válida.", 503);

                return new AsistenteAppConfig
                {
                    Compania = codigo,
                    NombreCompania = await NombreCompaniaAsync(codigo),
                    ClaudeApiKey = Requerida(variables, AsistenteConfigResolver.ClaveClaudeApiKey, codigo),
                    McpApiKey = Requerida(variables, AsistenteConfigResolver.ClaveMcpApiKey, codigo),
                    Modelo = Opcional(variables, AsistenteConfigResolver.ClaveClaudeModelo) ?? AsistenteConfigResolver.ModeloPorDefecto,
                    McpUrl = UrlDelMcp(Opcional(variables, AsistenteConfigResolver.ClaveMcpUrl), apiCompania, codigo),
                    CodigoVendedor = codigoVendedor,
                };
            }

            throw new AsistenteException("Credenciales no válidas. Sincroniza e intenta de nuevo.", 401);
        }

        /// <summary>Los bytes de "usuario:clave" de un encabezado "Basic ...", o null.</summary>
        private static byte[]? CredencialesBasic(string? autorizacion)
        {
            const string prefijo = "Basic ";
            if (autorizacion == null || !autorizacion.StartsWith(prefijo, StringComparison.OrdinalIgnoreCase))
                return null;
            try
            {
                byte[] bytes = Convert.FromBase64String(autorizacion[prefijo.Length..].Trim());
                return bytes.Length > 0 ? bytes : null;
            }
            catch (FormatException)
            {
                return null;
            }
        }

        private async Task<string> NombreCompaniaAsync(string codigo)
        {
            var tenants = await _tenantQueries.GetList() ?? new();
            string? nombre = tenants
                .FirstOrDefault(t => string.Equals((t.IDCompanyTenant ?? string.Empty).Trim(), codigo, StringComparison.OrdinalIgnoreCase))
                ?.NameCompanyTenant;
            return string.IsNullOrWhiteSpace(nombre) ? codigo : nombre.Trim();
        }

        // Mismas reglas que AsistenteConfigResolver para la URL del MCP.
        private static Uri UrlDelMcp(string? configurada, Uri apiCompania, string compania)
        {
            if (configurada != null)
            {
                if (Uri.TryCreate(configurada, UriKind.Absolute, out Uri? explicita) && explicita.Scheme == Uri.UriSchemeHttps)
                    return explicita;
                throw new AsistenteException($"La variable {AsistenteConfigResolver.ClaveMcpUrl} de {compania} no es una URL https válida.", 503);
            }

            string ruta = apiCompania.AbsolutePath.TrimEnd('/');
            int corte = ruta.IndexOf("/api/", StringComparison.OrdinalIgnoreCase);
            if (corte >= 0) ruta = ruta[..corte];
            else if (ruta.EndsWith("/api", StringComparison.OrdinalIgnoreCase)) ruta = ruta[..^4];

            return new Uri($"{apiCompania.Scheme}://{apiCompania.Authority}{ruta}/mcp");
        }

        private static string Requerida(Dictionary<string, string> variables, string clave, string compania) =>
            Opcional(variables, clave)
            ?? throw new AsistenteException($"El asistente no está configurado para {compania}: falta la variable {clave}.", 503);

        private static string? Opcional(Dictionary<string, string> variables, string clave) =>
            variables.TryGetValue(clave, out string? valor) && !string.IsNullOrWhiteSpace(valor) ? valor.Trim() : null;
    }
}
