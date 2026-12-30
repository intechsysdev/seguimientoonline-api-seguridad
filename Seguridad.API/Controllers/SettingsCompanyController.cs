using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Seguridad.Database;
using Seguridad.Models;
using Seguridad.Models.Dto;
using Seguridad.Service.Commands;
using Seguridad.Service.Queries;
using System.Security.Claims;

namespace Seguridad.API.Controllers
{
    /// <summary>Parámetros que la app EVA descarga para cada compañía. Solo para roles con el módulo Administración.</summary>
    // Parámetros por compañía que la app móvil baja de
    // ApplicationConfig/GetSettingsCompany, para consultarlos y cambiarlos desde
    // Seguimiento Online. Solo para roles con el módulo "Administración": el
    // portal ya esconde la página, pero la regla tiene que estar aquí también.
    // hoal
    // Crea su propio SettingsCompanyAdmin en vez de recibirlo
    // inyectado para no tener que registrarlo en Program.cs. h
    [Authorize]
    [Route("api/v1/[controller]")]
    [ApiController]
    public class SettingsCompanyController : ControllerBase
    {
        private const string ModuloRequerido = "Administración";

        private readonly SettingsCompanyAdmin _admin;
        private readonly IUserQueries _userQueries;
        private readonly IAudithCommand _audith;
        private readonly ILogger<SettingsCompanyController> _logger;

        public SettingsCompanyController(
            ApplicationDbContext context,
            IUserQueries userQueries,
            IAudithCommand audith,
            ILogger<SettingsCompanyController> logger)
        {
            _admin = new SettingsCompanyAdmin(context);
            _userQueries = userQueries;
            _audith = audith;
            _logger = logger;
        }

        /// <summary>Consultar los parámetros de una compañía</summary>
        /// <remarks>
        /// Devuelve en `Variables` los parámetros de la compañía y en `Servidores` la dirección de producción y
        /// la de pruebas.
        ///
        /// El valor de los parámetros privados no se devuelve: solo se sabe si lo tienen (`TieneValor`).
        /// </remarks>
        [HttpGet]
        [Route("GetByCompany/{company}")]
        public Task<ActionResult<SettingsCompaniaDto>> GetByCompany(string company) =>
            Ejecutar<SettingsCompaniaDto>(async () => Ok(await _admin.Listar(company)));

        /// <summary>Listar los nombres de parámetro disponibles</summary>
        /// <remarks>
        /// Devuelve el catálogo, que es común a todas las compañías. Los que tienen `Activa` en `false` no
        /// llegan a la app.
        /// </remarks>
        [HttpGet]
        [Route("GetCatalog")]
        public Task<ActionResult<List<SettingCatalogoDto>>> GetCatalog() =>
            Ejecutar<List<SettingCatalogoDto>>(async () => Ok(await _admin.Catalogo()));

        /// <summary>Crear o cambiar un parámetro</summary>
        /// <remarks>
        /// Con `IdConfig` cambia el valor de un parámetro que la compañía ya tiene. Sin `IdConfig` lo crea con
        /// el nombre de `ConfigName`, y si ese nombre no está en el catálogo, lo agrega.
        ///
        /// - El nombre solo lleva mayúsculas, números y guion bajo, hasta 50 caracteres.
        /// - El valor admite hasta 150 caracteres.
        /// - Un parámetro privado no se puede dejar vacío.
        ///
        /// El cambio queda en la auditoría, sin el valor.
        /// </remarks>
        [HttpPut]
        [Route("Save")]
        [ProducesResponseType(typeof(SettingAdminDto), 200)]
        [ProducesResponseType(typeof(string), 400)]
        [ProducesResponseType(typeof(string), 403)]
        [ProducesResponseType(typeof(string), 404)]
        [ProducesResponseType(typeof(string), 409)]
        public Task<ActionResult<SettingAdminDto>> Save(GuardarSettingDto item) =>
            Ejecutar<SettingAdminDto>(async () =>
            {
                var (variable, creada) = await _admin.Guardar(item);
                Auditar($"{(creada ? "Creó" : "Modificó")} parámetro {SettingsCompanyAdmin.NormalizarCompania(item.Compania)}.{variable.ConfigName}");
                return Ok(variable);
            });

        /// <summary>Quitar un parámetro a una compañía</summary>
        /// <remarks>
        /// Borra el valor de esa compañía. El nombre sigue en el catálogo para las demás. Queda en la
        /// auditoría.
        /// </remarks>
        [HttpDelete]
        [Route("Delete/{company}/{idConfig:int}")]
        [ProducesResponseType(typeof(bool), 200)]
        [ProducesResponseType(typeof(string), 403)]
        [ProducesResponseType(typeof(string), 404)]
        public Task<ActionResult<bool>> Delete(string company, int idConfig) =>
            Ejecutar<bool>(async () =>
            {
                var nombre = await _admin.Eliminar(company, idConfig);
                Auditar($"Eliminó parámetro {SettingsCompanyAdmin.NormalizarCompania(company)}.{nombre}");
                return Ok(true);
            });

        /// <summary>Permiso y errores comunes a todas las acciones.</summary>
        private async Task<ActionResult<T>> Ejecutar<T>(Func<Task<ActionResult<T>>> accion)
        {
            if (!await TieneModulo()) return StatusCode(StatusCodes.Status403Forbidden, "Tu rol no tiene el módulo de Administración.");
            try
            {
                return await accion();
            }
            catch (SettingsAdminException ex)
            {
                return StatusCode(ex.Estado, ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Parámetros por compañía: error inesperado");
                return StatusCode(StatusCodes.Status500InternalServerError, "No se pudo completar la operación con los parámetros.");
            }
        }

        private async Task<bool> TieneModulo()
        {
            var rol = User.FindFirst("Roles")?.Value;
            if (string.IsNullOrWhiteSpace(rol)) return false;
            var modulos = await _userQueries.GetModulesByRole(rol) ?? new List<ModuleRoleDto>();
            return modulos.Any(m => string.Equals(m.ModuleName?.Trim(), ModuloRequerido, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Deja quién cambió qué en la tabla Audith (la que lista la página de
        /// Auditoría). Sin valores: los de las privadas no se guardan en ningún
        /// lado. Un fallo aquí no deshace el cambio, solo queda en el log.
        /// </summary>
        /// 
        private void Auditar(string accion)
        {
            var usuario = User.FindFirst("Email")?.Value
                ?? User.FindFirst(ClaimTypes.Email)?.Value
                ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            try
            {
                _audith.Insert(new AudithE { UserName = usuario, Module = accion });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Parámetros por compañía: no se pudo auditar '{Accion}' de {Usuario}", accion, usuario);
            }
        }
    }
}
