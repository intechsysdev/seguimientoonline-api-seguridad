using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Seguridad.Service.Asistente;
using System.Security.Claims;

namespace Seguridad.API.Controllers
{
    public class AsistenteMensajeDto
    {
        /// <summary>"user" o "assistant".</summary>
        public string? Rol { get; set; }
        public string? Contenido { get; set; }
    }

    public class AsistentePeticion
    {
        /// <summary>Código de la compañía activa (IDCompanyTenant).</summary>
        public string? Compania { get; set; }

        /// <summary>La conversación completa, del mensaje más antiguo al más nuevo.</summary>
        public List<AsistenteMensajeDto>? Mensajes { get; set; }
    }

    /// <summary>Chat del asistente dentro de Seguimiento Online.</summary>
    // Chat del asistente de Seguimiento Online. La llave de Claude y la del MCP se
    // leen en el servidor (variables por compañía) y nunca viajan al navegador.
    [Authorize]
    [Route("api/v1/[controller]")]
    [ApiController]
    public class AsistenteController : ControllerBase
    {
        private readonly IAsistenteConfigResolver _config;
        private readonly IAsistenteService _asistente;
        private readonly ILogger<AsistenteController> _logger;

        public AsistenteController(
            IAsistenteConfigResolver config, IAsistenteService asistente, ILogger<AsistenteController> logger)
        {
            _config = config;
            _asistente = asistente;
            _logger = logger;
        }

        /// <summary>Saber si el asistente está disponible</summary>
        /// <remarks>
        /// Dice si el asistente está configurado para la compañía y si el usuario tiene acceso a ella. El
        /// portal lo usa para mostrar u ocultar el chat. Si `Disponible` es `false`, el motivo viene en
        /// `Motivo`.
        /// </remarks>
        // Dice si el asistente está configurado para la compañía, para que la web
        // muestre u oculte el botón del chat. No devuelve ninguna llave.
        [HttpGet]
        [Route("Estado/{compania}")]
        public async Task<IActionResult> Estado(string compania)
        {
            try
            {
                await _config.ResolverAsync(UsuarioId(), compania);
                return Ok(new { Disponible = true });
            }
            catch (AsistenteException ex)
            {
                return Ok(new { Disponible = false, Motivo = ex.Message });
            }
        }

        /// <summary>Preguntar al asistente</summary>
        /// <remarks>
        /// Responde la última pregunta de la conversación con los datos de la compañía. En `Mensajes` va la
        /// conversación completa, del mensaje más antiguo al más nuevo.
        ///
        /// La respuesta llega por partes (`text/event-stream`), con estos eventos:
        ///
        /// - `texto`: un fragmento de la respuesta. Hay que ir uniéndolos.
        /// - `herramienta`: qué dato está consultando.
        /// - `aviso`: un mensaje para mostrar al usuario.
        /// - `error`: no pudo terminar la respuesta.
        /// - `fin`: terminó.
        ///
        /// Límites: 1.000 caracteres por pregunta, 40 mensajes por conversación y 20 preguntas cada 5 minutos
        /// por usuario. Los errores anteriores a la respuesta llegan como JSON, con el texto en `Mensaje`.
        /// </remarks>
        // Responde el último mensaje de la conversación. La respuesta es un flujo
        // de eventos (text/event-stream): "texto", "herramienta", "aviso", "error" y
        // "fin". Los errores previos al flujo (permisos, configuración, límites)
        // salen como JSON { Mensaje } con su código HTTP.
        [HttpPost]
        [Route("Chat")]
        public async Task Chat([FromBody] AsistentePeticion peticion, CancellationToken cancellationToken)
        {
            AsistenteConfig config;
            List<AsistenteMensaje> historial;

            try
            {
                string usuario = UsuarioId();
                if (peticion == null || string.IsNullOrWhiteSpace(peticion.Compania))
                    throw new AsistenteException("Falta la compañía.");

                historial = AsistenteChat.Validar(peticion.Mensajes);
                config = await _config.ResolverAsync(usuario, peticion.Compania);
                if (!AsistenteChat.Permitir(usuario))
                    throw new AsistenteException("Has hecho muchas preguntas seguidas. Espera unos minutos e intenta de nuevo.", 429);
            }
            catch (AsistenteException ex)
            {
                await AsistenteChat.ResponderErrorAsync(Response, ex, cancellationToken);
                return;
            }

            await AsistenteChat.TransmitirAsync(HttpContext, _asistente, config, historial, _logger, cancellationToken);
        }

        private string UsuarioId() =>
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new AsistenteException("La sesión no es válida. Vuelve a iniciar sesión.", 401);
    }
}
