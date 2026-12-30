using Microsoft.Extensions.Logging;
using RestSharp;
using Seguridad.Models.Dto;
using Seguridad.Service.Queries;
using System;
using System.Text.Json;
using System.Threading.Tasks;

namespace Seguridad.Service.Correo
{
    public interface ICorreoHelper
    {
        /// <summary>
        /// Envía al usuario el enlace para cambiar su clave. Devuelve false si no se pudo enviar.
        /// </summary>
        Task<bool> EnviarRestablecerClave(string correo, string enlace);
    }

    /// <summary>
    /// Envío de correos por InfoBip, con la configuración "InfoBip" de la base de datos.
    /// Nunca escribir el enlace en el log: quien lo lea puede cambiar la clave del usuario.
    /// </summary>
    public class CorreoHelper : ICorreoHelper
    {
        private const string Remitente = "Recamier S.A. Seguimiento Online <evaonline@mensajeria.recamier.com>";
        private const string PlantillaEnlace = "239578";

        private readonly IApplicationConfigQueries _configQueries;
        private readonly ILogger<CorreoHelper> _logger;

        public CorreoHelper(IApplicationConfigQueries configQueries, ILogger<CorreoHelper> logger)
        {
            _configQueries = configQueries;
            _logger = logger;
        }

        public async Task<bool> EnviarRestablecerClave(string correo, string enlace)
        {
            try
            {
                ApplicationConfigDto? config = await _configQueries.GetValueByName("InfoBip");
                if (string.IsNullOrWhiteSpace(config?.UrlApi) || string.IsNullOrWhiteSpace(config.APIKeyApplicationsConfig))
                {
                    _logger.LogError("Correo de cambio de clave no enviado: falta la configuración InfoBip");
                    return false;
                }

                // Los nombres son los que espera la plantilla de InfoBip.
                var datos = JsonSerializer.Serialize(new { Usuario = enlace, Correo = correo, linkurl = enlace });

                using var client = new RestClient(new RestClientOptions(config.UrlApi) { Timeout = TimeSpan.FromSeconds(20) });
                var request = new RestRequest("", Method.Post) { AlwaysMultipartFormData = true };
                request.AddHeader("Authorization", $"App {config.APIKeyApplicationsConfig}");
                request.AddParameter("from", Remitente);
                request.AddParameter("to", correo);
                request.AddParameter("subject", "Resetear Contraseña Cuenta Seguimiento Online");
                request.AddParameter("templateId", PlantillaEnlace);
                request.AddParameter("defaultPlaceholders", datos);
                request.AddParameter("intermediateReport", "true");

                RestResponse response = await client.ExecuteAsync(request);
                if (!response.IsSuccessful)
                    _logger.LogError("Correo de cambio de clave no enviado: InfoBip respondió {Estado}", (int)response.StatusCode);

                return response.IsSuccessful;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Correo de cambio de clave no enviado");
                return false;
            }
        }
    }
}
