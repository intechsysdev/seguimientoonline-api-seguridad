using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Seguridad.Models;
using Seguridad.Models.Dto;
using Seguridad.Service.Commands;
using Seguridad.Service.Queries;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Seguridad.API.Controllers
{
    /// <summary>Compañías: servidor de cada una y usuarios que pueden entrar.</summary>
    [Authorize]
    [Route("api/v1/[controller]")]
    [ApiController]
    public class TenantsController : ControllerBase
    {
        IUserTenantCommand _userTenant;
        IUserTenantQueries _userTenantQueries;
        
        ITenantQueries _tenantQueries;
        ITenantCommand _tenantCommand;
        public TenantsController(IUserTenantCommand userTenant, IUserTenantQueries userTenantQueries,
            ITenantQueries tenantQueries, ITenantCommand tenantCommand)
        {
            _userTenant = userTenant;
            _userTenantQueries = userTenantQueries;
            _tenantQueries = tenantQueries;
            _tenantCommand = tenantCommand;
        }

        /// <summary>Dar a un usuario acceso a una compañía</summary>
        /// <remarks>
        /// Une un usuario con una compañía. `DefaultTenant` indica si será la que se abre al iniciar sesión.
        /// Hace lo mismo que `Tenants/InsertUserTenant`.
        /// </remarks>
        [HttpPost]
        [Route("InsertUser")]
        public int InsertUser(UserTenantE item)
        {
            return _userTenant.Insert(item);
        }

        /// <summary>Quitar a un usuario el acceso a una compañía</summary>
        /// <remarks>
        /// Recibe los datos en el cuerpo aunque es `DELETE`. Si su cliente HTTP no lo permite, use
        /// `Tenants/DeleteUserTenant`.
        /// </remarks>
        [HttpDelete]
        [Route("DeleteUser")]
        public bool DeleteUser(UserTenantE item)
        {
            return _userTenant.Delete(item);
        }

        /// <summary>Listar los usuarios de una compañía</summary>
        /// <remarks>
        /// Devuelve los usuarios que tienen acceso a la compañía, con su correo y su teléfono.
        /// </remarks>
        [AllowAnonymous]
        [HttpGet]
        [Route("GetListByTenant/{tenant}")]
        public async Task<List<UserTenantDto>> GetListByTenant(string tenant)
        {
            return await _userTenantQueries.GetListByTenant(tenant);
        }

        /// <summary>Listar las compañías</summary>
        /// <remarks>
        /// Devuelve todas las compañías, incluidas las de pruebas (terminan en `_TEST`). Incluye los datos de
        /// conexión de cada una: no los muestre ni los guarde en registros.
        /// </remarks>
        [HttpGet]
        [Route("GetList")]
        public async Task<List<TenantE>> GetList()
        {
            return await _tenantQueries.GetList();
        }

        /// <summary>Consultar una compañía</summary>
        /// <remarks>
        /// Devuelve los datos de una compañía por su identificador, con sus datos de conexión. Responde 204 si
        /// no existe.
        /// </remarks>
        [HttpGet]
        [Route("GetDetail/{tenant}")]
        public async Task<TenantE> GetDetail(Guid tenant)
        {
            return await _tenantQueries.GetDetail(tenant);
        }

        /// <summary>Crear una compañía</summary>
        /// <remarks>
        /// El identificador lo asigna el API, y `NameTenant` queda igual a `IDCompanyTenant`.
        ///
        /// Para crear el ambiente de pruebas de una compañía, use su código terminado en `_TEST`, por ejemplo
        /// `RE_TEST`.
        /// </remarks>
        [HttpPost]
        [Route("Insert")]
        public int Insert(TenantE item)
        {
            return _tenantCommand.Insert(item);
        }

        /// <summary>Actualizar una compañía</summary>
        /// <remarks>
        /// Reemplaza los nombres, el código, el servidor, las credenciales y la zona horaria. Envíe todos los
        /// campos: los que falten quedan vacíos.
        ///
        /// No cambia `CountryCode`. Devuelve `true` aunque la compañía no exista.
        /// </remarks>
        [HttpPut]
        [Route("Update")]
        public bool Update(TenantE item)
        {
            return _tenantCommand.Update(item);
        }

        /// <summary>Eliminar una compañía</summary>
        /// <remarks>
        /// Borra la compañía. No se puede deshacer. Devuelve `true` aunque no exista.
        /// </remarks>
        [HttpDelete]
        [Route("Delete/{tenantId}")]
        public bool Delete(Guid tenantId)
        {
            return _tenantCommand.Delete(tenantId);
        }

        /// <summary>Dar a un usuario acceso a una compañía (alternativa)</summary>
        /// <remarks>
        /// Hace exactamente lo mismo que `Tenants/InsertUser`.
        /// </remarks>
        [HttpPost]
        [Route("InsertUserTenant")]
        public int InsertUserTenant(UserTenantE item)
        {
            return _userTenant.Insert(item);
        }

        /// <summary>Quitar a un usuario el acceso a una compañía (alternativa)</summary>
        /// <remarks>
        /// Hace lo mismo que `Tenants/DeleteUser`, pero con `POST`. Aunque usa `POST`, borra.
        /// </remarks>
        [HttpPost]
        [Route("DeleteUserTenant")]
        public bool DeleteUserTenant(UserTenantE item)
        {
            return _userTenant.Delete(item);
        }

        /// <summary>Listar las compañías de un usuario</summary>
        /// <remarks>
        /// Devuelve las compañías a las que puede entrar el usuario, con la dirección y las credenciales de su
        /// API. `DefaultTenant` marca la que se abre primero. No muestre las credenciales ni las guarde en
        /// registros.
        /// </remarks>
        [HttpGet]
        [Route("GetListByUser/{userid}")]
        public async Task<List<TenantDto>> GetListByUser(string userid)
        {
            return await _userTenantQueries.GetListByUser(userid);
        }

        /// <summary>Establecer la compañía por defecto de un usuario</summary>
        /// <remarks>
        /// Deja la compañía indicada como la que se abre al iniciar sesión.
        ///
        /// **Aunque usa `DELETE`, no borra nada.** El verbo se conserva por compatibilidad.
        /// </remarks>
        [HttpDelete]
        [Route("AssignmentCompany/{tenantId}/{userId}")]
        public bool AssignmentCompany(string tenantId, string userId)
        {
            return _userTenant.AssignmentCompany(tenantId, userId);
        }

    }
}
