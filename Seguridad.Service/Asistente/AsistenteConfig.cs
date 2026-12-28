using Seguridad.Models;
using Seguridad.Models.Dto;
using Seguridad.Service.Queries;

namespace Seguridad.Service.Asistente
{
    /// <summary>Lo que el asistente necesita para atender a una compañía.</summary>
    public class AsistenteConfig
    {
        public required string Compania { get; init; }
        public required string NombreCompania { get; init; }
        public required string ClaudeApiKey { get; init; }
        public required string Modelo { get; init; }
        public required Uri McpUrl { get; init; }
        public required string McpApiKey { get; init; }
    }

    /// <summary>
    /// Error con un mensaje que se le puede mostrar al usuario del chat. Todo lo
    /// demás (excepciones de la base, del MCP o de Claude) se registra en el log y
    /// se traduce a uno de estos.
    /// </summary>
    public class AsistenteException : Exception
    {
        public int Codigo { get; }

        public AsistenteException(string mensaje, int codigo = 400, Exception? causa = null) : base(mensaje, causa)
        {
            Codigo = codigo;
        }
    }

    public interface IAsistenteConfigResolver
    {
        /// <summary>
        /// Configuración del asistente para una compañía, validando que el usuario
        /// la tenga asignada. Lanza <see cref="AsistenteException"/> si no tiene
        /// acceso o si a la compañía le faltan las variables.
        /// </summary>
        Task<AsistenteConfig> ResolverAsync(string userId, string compania);
    }

    /// <summary>
    /// Arma la configuración con lo que ya existe en Seguridad:
    ///  - La compañía y la URL de su API salen de las compañías asignadas al
    ///    usuario (GetListTenantsByUser): nadie consulta una compañía que no tiene.
    ///  - Las llaves salen de GetListSettingsByCompany, igual que SERVIDOR o las
    ///    variables de WhatsApp:
    ///      CLAUDEAPIKEY  llave del API de Claude (obligatoria)
    ///      MCPAPIKEY     llave del MCP del API de la compañía; es el valor de
    ///                    Mcp:ApiKey en ese servidor (obligatoria)
    ///      CLAUDEMODEL   modelo a usar (opcional; por defecto claude-opus-5-5)
    ///      MCPURL        URL del MCP (opcional; por defecto la URL del API de la
    ///                    compañía + /mcp)
    /// </summary>
    public class AsistenteConfigResolver : IAsistenteConfigResolver
    {
        public const string ClaveClaudeApiKey = "CLAUDEAPIKEY";
        public const string ClaveClaudeModelo = "CLAUDEMODEL";
        public const string ClaveMcpApiKey = "MCPAPIKEY";
        public const string ClaveMcpUrl = "MCPURL";
        public const string ClaveServidor = "SERVIDOR";
        public const string ModeloPorDefecto = "claude-opus-5-5";

        private readonly IUserTenantQueries _userTenantQueries;
        private readonly IApplicationConfigQueries _applicationConfigQueries;

        public AsistenteConfigResolver(
            IUserTenantQueries userTenantQueries,
            IApplicationConfigQueries applicationConfigQueries)
        {
            _userTenantQueries = userTenantQueries;
            _applicationConfigQueries = applicationConfigQueries;
        }

        public async Task<AsistenteConfig> ResolverAsync(string userId, string compania)
        {
            string codigo = (compania ?? string.Empty).Trim();
            if (codigo.Length == 0)
                throw new AsistenteException("Falta la compañía.");

            List<TenantDto> asignadas = await _userTenantQueries.GetListByUser(userId) ?? new();
            TenantDto? tenant = asignadas.FirstOrDefault(t =>
                string.Equals((t.IDCompanyTenant ?? string.Empty).Trim(), codigo, StringComparison.OrdinalIgnoreCase));

            if (tenant == null)
                throw new AsistenteException("No tienes asignada esa compañía.", 403);

            if (!Uri.TryCreate((tenant.APIUrlTenant ?? string.Empty).Trim(), UriKind.Absolute, out Uri? apiCompania))
                throw new AsistenteException($"La compañía {codigo} no tiene una URL de API válida.", 503);

            Dictionary<string, string> variables = await LeerVariablesAsync(codigo, apiCompania);

            string claudeApiKey = Requerida(variables, ClaveClaudeApiKey, codigo);
            string mcpApiKey = Requerida(variables, ClaveMcpApiKey, codigo);

            return new AsistenteConfig
            {
                Compania = codigo.ToUpperInvariant(),
                NombreCompania = string.IsNullOrWhiteSpace(tenant.NameCompanyTenant) ? codigo : tenant.NameCompanyTenant.Trim(),
                ClaudeApiKey = claudeApiKey,
                McpApiKey = mcpApiKey,
                Modelo = Opcional(variables, ClaveClaudeModelo) ?? ModeloPorDefecto,
                McpUrl = UrlDelMcp(Opcional(variables, ClaveMcpUrl), apiCompania, codigo),
            };
        }

        /// <summary>
        /// GetListSettingsByCompany separa producción y pruebas con @isProd, y el
        /// usuario no elige ambiente: se usa el juego de variables cuyo SERVIDOR es
        /// el mismo API que la compañía tiene configurado en Seguridad. Si ninguno
        /// coincide, el primero que traiga la llave de Claude.
        /// </summary>
        private async Task<Dictionary<string, string>> LeerVariablesAsync(string compania, Uri apiCompania)
        {
            Dictionary<string, string>? conLlave = null;

            foreach (bool esProduccion in new[] { true, false })
            {
                List<SettingsCompanyE> filas = await _applicationConfigQueries
                    .GetSettingsCompanyConPrivadas(compania, esProduccion) ?? new();

                // El SP puede repetir un nombre: se conserva la primera fila (ToDictionary fallaría).
                var variables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var fila in filas)
                {
                    string nombre = (fila.ConfigName ?? string.Empty).Trim();
                    if (nombre.Length > 0 && !variables.ContainsKey(nombre))
                        variables[nombre] = (fila.Value ?? string.Empty).Trim();
                }

                if (variables.Count == 0) continue;

                if (MismoServidor(Opcional(variables, ClaveServidor), apiCompania))
                    return variables;

                if (conLlave == null && Opcional(variables, ClaveClaudeApiKey) != null)
                    conLlave = variables;
            }

            return conLlave ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>SERVIDOR viene como "https://host:puerto/api/v1/;usuario:clave".</summary>
        private static bool MismoServidor(string? servidor, Uri apiCompania)
        {
            string url = (servidor ?? string.Empty).Split(';')[0].Trim();
            return Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) &&
                   string.Equals(uri.Authority, apiCompania.Authority, StringComparison.OrdinalIgnoreCase);
        }

        private static Uri UrlDelMcp(string? configurada, Uri apiCompania, string compania)
        {
            if (configurada != null)
            {
                if (Uri.TryCreate(configurada, UriKind.Absolute, out Uri? explicita) && explicita.Scheme == Uri.UriSchemeHttps)
                    return explicita;
                throw new AsistenteException($"La variable {ClaveMcpUrl} de {compania} no es una URL https válida.", 503);
            }

            // El MCP vive en la raíz del API de la compañía: https://host:puerto/mcp.
            // Si la URL guardada trae la ruta del API (/api/v1/), se quita.
            string ruta = apiCompania.AbsolutePath.TrimEnd('/');
            int corte = ruta.IndexOf("/api/", StringComparison.OrdinalIgnoreCase);
            if (corte >= 0) ruta = ruta[..corte];
            else if (ruta.EndsWith("/api", StringComparison.OrdinalIgnoreCase)) ruta = ruta[..^4];

            return new Uri($"{apiCompania.Scheme}://{apiCompania.Authority}{ruta}/mcp");
        }

        private static string Requerida(Dictionary<string, string> variables, string clave, string compania) =>
            Opcional(variables, clave)
            ?? throw new AsistenteException(
                $"El asistente no está configurado para {compania}: falta la variable {clave}.", 503);

        private static string? Opcional(Dictionary<string, string> variables, string clave) =>
            variables.TryGetValue(clave, out string? valor) && !string.IsNullOrWhiteSpace(valor) ? valor.Trim() : null;
    }
}
