using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Seguridad.Service.MobiControl;
using Seguridad.Service.Queries;

namespace Seguridad.API.Controllers
{
    public class MobiControlDispositivosPeticion
    {
        /// <summary>Códigos de vendedor: en MobiControl el equipo se llama como su vendedor.</summary>
        public List<string?>? Nombres { get; set; }
    }

    /// <summary>
    /// Puente entre Seguimiento Online y MobiControl, que no acepta llamadas desde
    /// el navegador (CORS). Solo expone las operaciones que usa el portal.
    ///
    /// Crea su propio <see cref="MobiControlService"/> en vez de recibirlo inyectado
    /// para no tener que registrarlo en Program.cs.
    /// </summary>
    [Authorize]
    [Route("api/v1/[controller]")]
    [ApiController]
    public class MobiControlController : ControllerBase
    {
        private readonly MobiControlService _mobiControl;

        public MobiControlController(IApplicationConfigQueries config, ILogger<MobiControlController> logger)
        {
            _mobiControl = new MobiControlService(config, logger);
        }

        /// <summary>Dice si hay conexión con MobiControl. No devuelve credenciales ni token.</summary>
        [HttpGet]
        [Route("Estado")]
        public Task<IActionResult> Estado(CancellationToken ct) => Responder(async () =>
        {
            await _mobiControl.VerificarAsync(ct);
            return new { Disponible = true };
        });

        /// <summary>Es POST porque la lista de vendedores puede no caber en la URL.</summary>
        [HttpPost]
        [Route("Dispositivos")]
        public Task<IActionResult> Dispositivos([FromBody] MobiControlDispositivosPeticion peticion, CancellationToken ct) =>
            Responder(async () => await _mobiControl.DispositivosAsync(peticion.Nombres, ct));

        [HttpGet]
        [Route("Dispositivos/{deviceId}/UltimaUbicacion")]
        public Task<IActionResult> UltimaUbicacion(string deviceId, CancellationToken ct) =>
            Responder(async () => await _mobiControl.UltimaUbicacionAsync(deviceId, ct));

        /// <summary>Trazas GPS entre dos días, en formato yyyy-MM-dd.</summary>
        [HttpGet]
        [Route("Dispositivos/{deviceId}/Recorrido")]
        public Task<IActionResult> Recorrido(
            string deviceId, [FromQuery] string? desde, [FromQuery] string? hasta, CancellationToken ct) =>
            Responder(async () => await _mobiControl.RecorridoAsync(deviceId, desde, hasta, ct));

        /// <summary>Pide al equipo que reporte su posición.</summary>
        [HttpPost]
        [Route("Dispositivos/{deviceId}/Localizar")]
        public Task<IActionResult> Localizar(string deviceId, CancellationToken ct) => Responder(async () =>
        {
            await _mobiControl.LocalizarAsync(deviceId, ct);
            return null;
        });

        private async Task<IActionResult> Responder(Func<Task<object?>> accion)
        {
            try
            {
                return Ok(await accion());
            }
            catch (MobiControlException ex)
            {
                return StatusCode(ex.Codigo, new { Mensaje = ex.Message });
            }
        }
    }
}
