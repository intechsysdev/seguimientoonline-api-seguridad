using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Seguridad.Service.Asistente;
using Seguridad.Service.Queries;

namespace Seguridad.API.Controllers
{
    public class AsistenteAppPeticion
    {
        /// <summary>Código de la compañía (cmpy de la app).</summary>
        public string? Compania { get; set; }

        /// <summary>Código del vendedor que inició sesión en la app (rusu_codusu).</summary>
        public string? Vendedor { get; set; }

        /// <summary>La conversación completa, del mensaje más antiguo al más nuevo.</summary>
        public List<AsistenteMensajeDto>? Mensajes { get; set; }
    }

    /// <summary>
    /// Chat del asistente desde la app EVA. La app no tiene sesión en Seguridad:
    /// se autentica con las credenciales Basic del API de la compañía (EVAAPI) y
    /// el servidor limita las consultas a los datos del vendedor. Mismo flujo de
    /// eventos que el chat del portal (api/v1/Asistente/Chat).
    /// </summary>
    [AllowAnonymous]
    [Route("api/v1/[controller]")]
    [ApiController]
    public class AsistenteAppController : ControllerBase
    {
        private readonly IApplicationConfigQueries _applicationConfigQueries;
        private readonly ITenantQueries _tenantQueries;
        private readonly IAsistenteService _asistente;
        private readonly ILogger<AsistenteAppController> _logger;

        public AsistenteAppController(
            IApplicationConfigQueries applicationConfigQueries, ITenantQueries tenantQueries,
            IAsistenteService asistente, ILogger<AsistenteAppController> logger)
        {
            _applicationConfigQueries = applicationConfigQueries;
            _tenantQueries = tenantQueries;
            _asistente = asistente;
            _logger = logger;
        }

        /// <summary>
        /// Responde el último mensaje. Flujo text/event-stream con los eventos
        /// "texto", "herramienta", "aviso", "error" y "fin"; los errores previos
        /// (credenciales, asistente inactivo, límites) salen como JSON { Mensaje }.
        /// </summary>
        [HttpPost]
        [Route("Chat")]
        public async Task Chat([FromBody] AsistenteAppPeticion peticion, CancellationToken cancellationToken)
        {
            AsistenteAppConfig config;
            List<AsistenteMensaje> historial;

            try
            {
                if (_asistente is not IAsistenteConAlcanceVendedor)
                    throw new AsistenteException("El asistente aún no está disponible en la app.", 503);

                historial = AsistenteChat.Validar(peticion?.Mensajes);
                config = await new AsistenteAppConfigResolver(_applicationConfigQueries, _tenantQueries)
                    .ResolverAsync(peticion?.Compania, Request.Headers.Authorization.ToString(), peticion?.Vendedor);

                if (!AsistenteChat.Permitir($"app:{config.Compania}:{config.CodigoVendedor.ToUpperInvariant()}"))
                    throw new AsistenteException("Has hecho muchas preguntas seguidas. Espera unos minutos e intenta de nuevo.", 429);
            }
            catch (AsistenteException ex)
            {
                if (ex.Codigo == StatusCodes.Status401Unauthorized)
                    _logger.LogWarning("AsistenteApp: credenciales rechazadas para {Compania} desde {Ip}",
                        peticion?.Compania, HttpContext.Connection.RemoteIpAddress);
                await AsistenteChat.ResponderErrorAsync(Response, ex, cancellationToken);
                return;
            }

            await AsistenteChat.TransmitirAsync(HttpContext, _asistente, config, historial, _logger, cancellationToken);
        }
    }
}
