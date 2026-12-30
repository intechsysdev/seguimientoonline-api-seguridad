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

    /// <summary>Ubicación y estado de los equipos de los vendedores, consultados en MobiControl.</summary>
    // Puente entre Seguimiento Online y MobiControl, que no acepta llamadas desde
    // el navegador (CORS). Solo expone las operaciones que usa el portal.
    //
    // Crea su propio MobiControlService en vez de recibirlo inyectado
    // para no tener que registrarlo en Program.cs.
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

        /// <summary>Saber si hay conexión con MobiControl</summary>
        /// <remarks>
        /// Responde `Disponible` en `true` si la conexión funciona. Si no, responde 502, 503 o 504 con el
        /// motivo en `Mensaje`.
        /// </remarks>
        // Dice si hay conexión con MobiControl. No devuelve credenciales ni token.
        [HttpGet]
        [Route("Estado")]
        public Task<IActionResult> Estado(CancellationToken ct) => Responder(async () =>
        {
            await _mobiControl.VerificarAsync(ct);
            return new { Disponible = true };
        });

        /// <summary>Consultar los equipos de varios vendedores</summary>
        /// <remarks>
        /// Recibe los códigos de vendedor en `Nombres` (máximo 500) y devuelve sus equipos: si están en línea,
        /// última conexión, señal y batería. Los que no tienen equipo no aparecen.
        /// </remarks>
        // Es POST porque la lista de vendedores puede no caber en la URL.
        [HttpPost]
        [Route("Dispositivos")]
        public Task<IActionResult> Dispositivos([FromBody] MobiControlDispositivosPeticion peticion, CancellationToken ct) =>
            Responder(async () => await _mobiControl.DispositivosAsync(peticion.Nombres, ct));

        /// <summary>Consultar la última ubicación de un equipo</summary>
        /// <remarks>
        /// Devuelve la latitud, la longitud y la hora en que se tomaron. Responde 204 si el equipo nunca ha
        /// reportado y 404 si MobiControl no lo conoce.
        /// </remarks>
        [HttpGet]
        [Route("Dispositivos/{deviceId}/UltimaUbicacion")]
        public Task<IActionResult> UltimaUbicacion(string deviceId, CancellationToken ct) =>
            Responder(async () => await _mobiControl.UltimaUbicacionAsync(deviceId, ct));

        /// <summary>Consultar el recorrido de un equipo</summary>
        /// <remarks>
        /// Devuelve los puntos GPS entre dos días, ambos incluidos, en hora de Colombia. Las dos fechas son
        /// obligatorias.
        /// </remarks>
        // Trazas GPS entre dos días, en formato yyyy-MM-dd.
        [HttpGet]
        [Route("Dispositivos/{deviceId}/Recorrido")]
        public Task<IActionResult> Recorrido(
            string deviceId, [FromQuery] string? desde, [FromQuery] string? hasta, CancellationToken ct) =>
            Responder(async () => await _mobiControl.RecorridoAsync(deviceId, desde, hasta, ct));

        /// <summary>Pedir a un equipo que reporte su ubicación</summary>
        /// <remarks>
        /// Envía la orden al equipo. No devuelve la ubicación: espere unos segundos y consulte
        /// `UltimaUbicacion`. Si el equipo está apagado o sin señal, reporta cuando se conecte.
        /// </remarks>
        // Pide al equipo que reporte su posición.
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
