using RestSharp;
using Seguridad.Models.Dto;
using System;
using System.Text.Json;
using System.Threading.Tasks;

namespace Seguridad.Service.Eva
{
    public interface IWhatsAppHelper
    {
        Task<ApiResponse<string>> SendCallback(GupshupCallback message, string url);
    }

    public class WhatsAppHelper : IWhatsAppHelper
    {
        /// <summary>
        /// Reenvía el callback de Gupshup al endpoint del API del tenant
        /// (POST {APIUrlTenant}/api/WhatsApp/callback). Ese endpoint es anónimo,
        /// por eso no se envían credenciales.
        /// </summary>
        public async Task<ApiResponse<string>> SendCallback(GupshupCallback message, string url)
        {
            try
            {
                var client = new RestClient($"{url.TrimEnd('/')}/api/WhatsApp/callback");
                var request = new RestRequest("", Method.Post);

                var body = JsonSerializer.Serialize(message);
                request.AddParameter("application/json", body, ParameterType.RequestBody);
                request.AddHeader("accept", "application/json");

                RestResponse response = await client.ExecuteAsync(request);

                if (!response.IsSuccessful)
                {
                    // El API destino puede responder con cuerpo de error (404, 500, ...);
                    // se devuelve el contenido para poder diagnosticar desde el log.
                    string detalle = !string.IsNullOrWhiteSpace(response.Content)
                        ? response.Content!
                        : (response.ErrorMessage ?? "Error en la solicitud");

                    return ApiResponse<string>.Error(detalle, (int)response.StatusCode);
                }

                return ApiResponse<string>.Success(response.Content ?? string.Empty);
            }
            catch (Exception ex)
            {
                return ApiResponse<string>.Error(ex.Message);
            }
        }
    }
}
