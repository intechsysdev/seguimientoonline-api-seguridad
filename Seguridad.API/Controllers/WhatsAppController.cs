using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Seguridad.Models;
using Seguridad.Models.Dto;
using Seguridad.Service.Eva;
using Seguridad.Service.Queries;
using System.Text.Json.Nodes;

namespace Seguridad.API.Controllers
{
    /// <summary>Recepción de eventos de WhatsApp y entrega a la compañía correspondiente.</summary>
    // Pasamanos del callback de WhatsApp (Gupshup): Gupshup apunta a este API,
    // aquí se resuelve el tenant por el country_code que viene en el payload y
    // el mensaje se reenvía sin modificar al API del tenant correspondiente.
    [Route("api/v1/[controller]")]
    [ApiController]
    public class WhatsAppController : ControllerBase
    {
        private readonly ITenantQueries _tenantQueries;
        private readonly IWhatsAppHelper _whatsAppHelper;
        private readonly ILogger<WhatsAppController> _logger;

        public WhatsAppController(ITenantQueries tenantQueries, IWhatsAppHelper whatsAppHelper, ILogger<WhatsAppController> logger)
        {
            _tenantQueries = tenantQueries;
            _whatsAppHelper = whatsAppHelper;
            _logger = logger;
        }

        /// <summary>Recibir un evento de Gupshup</summary>
        /// <remarks>
        /// Lo llama Gupshup, no la app ni el portal. Lee el indicativo del país (`country_code`) dentro de
        /// `payload`, busca la compañía que lo tiene en `CountryCode` y le reenvía el evento sin modificarlo.
        ///
        /// Si el evento no trae indicativo o ninguna compañía lo tiene, responde 200 para que Gupshup no lo
        /// repita, y explica el motivo en `Message`.
        /// </remarks>
        [AllowAnonymous]
        [HttpPost]
        [Route("callback")]
        [ProducesResponseType(typeof(ApiResponse<string>), 200)]
        [ProducesResponseType(typeof(string), 400)]
        [ProducesResponseType(typeof(ApiResponse<string>), 500)]
        public async Task<IActionResult> Callback([FromBody] GupshupCallback message)
        {
            try
            {
                if (message == null)
                {
                    return BadRequest("El mensaje no es válido.");
                }

                string? countryCode = LeerCountryCode(message.payload);

                if (string.IsNullOrWhiteSpace(countryCode))
                {
                    // Sin country_code no hay forma de saber a qué tenant pertenece.
                    // Se responde 200 para que Gupshup no reintente indefinidamente.
                    _logger.LogWarning("Callback WhatsApp sin country_code: payload={Payload}", message.payload?.ToJsonString());
                    return Ok(ApiResponse<string>.Error("El callback no trae country_code.", 200));
                }

                TenantE tenant = await _tenantQueries.GetDetailByCountry(countryCode);

                if (tenant == null || string.IsNullOrWhiteSpace(tenant.APIUrlTenant))
                {
                    _logger.LogWarning("No hay tenant con API configurada para country_code={CountryCode}", countryCode);
                    return Ok(ApiResponse<string>.Error($"No hay tenant configurado para el country_code {countryCode}.", 200));
                }

                var result = await _whatsAppHelper.SendCallback(message, tenant.APIUrlTenant);

                if (result.StatusCode != 200)
                {
                    _logger.LogWarning(
                        "Error reenviando callback WhatsApp: country_code={CountryCode} tenant={Tenant} status={Status} detalle={Detalle}",
                        countryCode, tenant.NameTenant, result.StatusCode, result.Message);
                }

                return StatusCode(result.StatusCode, (object)result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error procesando el callback de WhatsApp");
                return StatusCode(500, ApiResponse<string>.Error(ex.Message, 500));
            }
        }

        /// <summary>
        /// El country_code (indicativo del país) llega dentro del payload de Gupshup.
        /// Según el tipo de callback puede venir en payload.sender.country_code o,
        /// en payloads anidados, en payload.payload.sender.country_code.
        /// </summary>
        private static string? LeerCountryCode(JsonObject? payload)
        {
            if (payload == null) return null;

            string? valor = LeerTexto(payload["sender"] as JsonObject, "country_code")
                            ?? LeerTexto((payload["payload"] as JsonObject)?["sender"] as JsonObject, "country_code")
                            ?? LeerTexto(payload["payload"] as JsonObject, "country_code")
                            ?? LeerTexto(payload, "country_code");

            return string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
        }

        /// <summary>
        /// Lee una propiedad de un JsonObject sin lanzar excepción si no existe o si
        /// el valor no es una cadena (algunos payloads traen el indicativo como número).
        /// </summary>
        private static string? LeerTexto(JsonObject? obj, string prop)
        {
            if (obj == null) return null;
            if (!obj.TryGetPropertyValue(prop, out var node) || node == null) return null;
            try { return node.GetValue<string>(); }
            catch { return node.ToString(); }
        }
    }
}
