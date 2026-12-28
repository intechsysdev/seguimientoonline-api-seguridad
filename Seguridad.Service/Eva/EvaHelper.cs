using RestSharp;
using Seguridad.Models.Dto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Seguridad.Service.Eva
{
    public interface IEvaHelper
    {
        Task<ApiResponse<string>> InsertCash(mob_rcashrecp_payment payment, string url);
        Task<ApiResponse<string>> UpdateEstadoYMarca(mob_rcashrecp_payment_updated updated, string url);
        Task<ApiResponse<string>> UpdatePaymentsFromTransfers(Dictionary<string, string> config, string url);
        Task<ApiResponse<bool>> CheckPaymentExists(Dictionary<string, string> config, string cmpy, string transaccionNumero, int inv, string url);
    }
    public class EvaHelper : IEvaHelper
    {
        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public async Task<ApiResponse<string>> InsertCash(mob_rcashrecp_payment payment, string url)
        {
            try
            {
                var client = new RestClient($"{url}cartera/GenerateCashRecp");
                var request = new RestRequest("", Method.Post);
                var body = JsonSerializer.Serialize(payment);
                request.AddParameter("application/json", body, ParameterType.RequestBody);
                request.AddHeader("accept", "application/json");
                RestResponse response = await client.ExecuteAsync(request);

                if (!response.IsSuccessful)
                    return ApiResponse<string>.Error(response.ErrorMessage ?? "Error en la solicitud", (int)(response.StatusCode));

                var result = JsonSerializer.Deserialize<ApiResponse<string>>(response.Content!, _jsonOptions);
                return result ?? ApiResponse<string>.Error("Respuesta vacía del servidor");
            }
            catch (Exception ex)
            {
                return ApiResponse<string>.Error(ex.Message);
            }
        }

        public async Task<ApiResponse<string>> UpdateEstadoYMarca(mob_rcashrecp_payment_updated updated, string url)
        {
            try
            {
                var client = new RestClient($"{url}cartera/UpdateCashRecp");
                var request = new RestRequest("", Method.Post);
                var body = JsonSerializer.Serialize(updated);
                request.AddParameter("application/json", body, ParameterType.RequestBody);
                request.AddHeader("accept", "application/json");
                RestResponse response = await client.ExecuteAsync(request);

                if (!response.IsSuccessful)
                    return ApiResponse<string>.Error(response.ErrorMessage ?? "Error en la solicitud", (int)(response.StatusCode));

                var result = JsonSerializer.Deserialize<ApiResponse<string>>(response.Content!, _jsonOptions);
                return result ?? ApiResponse<string>.Error("Respuesta vacía del servidor");
            }
            catch (Exception ex)
            {
                return ApiResponse<string>.Error(ex.Message);
            }
        }

        public async Task<ApiResponse<string>> UpdatePaymentsFromTransfers(Dictionary<string, string> config, string url)
        {
            try
            {
                var client = new RestClient($"{url}cartera/UpdatePaymentsFromTransfers");
                var request = new RestRequest("", Method.Post);
                var body = JsonSerializer.Serialize(config);
                request.AddParameter("application/json", body, ParameterType.RequestBody);
                request.AddHeader("accept", "application/json");
                RestResponse response = await client.ExecuteAsync(request);

                if (!response.IsSuccessful)
                    return ApiResponse<string>.Error(response.ErrorMessage ?? "Error en la solicitud", (int)(response.StatusCode));

                var result = JsonSerializer.Deserialize<ApiResponse<string>>(response.Content!, _jsonOptions);
                return result ?? ApiResponse<string>.Error("Respuesta vacía del servidor");
            }
            catch (Exception ex)
            {
                return ApiResponse<string>.Error(ex.Message);
            }
        }

        public async Task<ApiResponse<bool>> CheckPaymentExists(Dictionary<string, string> config, string cmpy, string transaccionNumero, int inv, string url)
        {
            try
            {
                var client = new RestClient($"{url}cartera/CheckPaymentExists/{cmpy}/{transaccionNumero}/{inv}");
                var request = new RestRequest("", Method.Get);
                request.AddHeader("accept", "application/json");
                RestResponse response = await client.ExecuteAsync(request);

                if (!response.IsSuccessful)
                    return ApiResponse<bool>.Error(response.ErrorMessage ?? "Error en la solicitud", (int)(response.StatusCode));

                var result = JsonSerializer.Deserialize<ApiResponse<bool>>(response.Content!, _jsonOptions);
                return result ?? ApiResponse<bool>.Error("Respuesta vacía del servidor");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Error(ex.Message);
            }
        }
    }
}
