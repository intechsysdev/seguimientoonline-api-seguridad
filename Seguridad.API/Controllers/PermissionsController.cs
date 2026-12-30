using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Seguridad.Models;
using Seguridad.Models.Dto;
using Seguridad.Models.Identity;
using Seguridad.Service.Commands;
using Seguridad.Service.Queries;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Seguridad.API.Controllers
{
    /// <summary>Qué módulos abre cada rol y qué puede hacer en ellos.</summary>
    [Authorize]
    [Route("api/v1/[controller]")]
    [ApiController]
    public class PermissionsController : ControllerBase
    {
        IPermissionQueries _permissionsQueries;
        IPermissionCommand _permissionCommand;
        public PermissionsController(IPermissionQueries permissionsQueries, IPermissionCommand permissionCommand)
        {
            _permissionsQueries = permissionsQueries;
            _permissionCommand = permissionCommand;
        }

        /// <summary>Listar los permisos</summary>
        /// <remarks>
        /// Devuelve todos los permisos creados, activos e inactivos.
        /// </remarks>
        [HttpGet]
        [Route("GetList")]
        public async Task<List<PermissionE>> GetList()
        {
            return await _permissionsQueries.GetList();
        }

        /// <summary>Listar los módulos del portal</summary>
        /// <remarks>
        /// Devuelve los módulos con su nivel. `ParentId` indica de qué módulo dependen.
        /// </remarks>
        [HttpGet]
        [Route("GetModulesList")]
        public async Task<List<ModuleE>> GetModulesList()
        {
            return await _permissionsQueries.GetModulesList();
        }

        

        /// <summary>Listar los roles que tienen un permiso</summary>
        /// <remarks>
        /// Cada fila trae el `Id` de la asignación, que es el que recibe `Permissions/DeletePermissionRole`.
        /// </remarks>
        [HttpGet]
        [Route("GetRolesByPermissionList/{permissionId}")]
        public async Task<List<PermissionRoleAssigmentE>> GetRolesByPermissionList(string permissionId)
        {
            return await _permissionsQueries.GetRolesByPermissionList(permissionId);
        }

        /// <summary>Crear un permiso</summary>
        /// <remarks>
        /// Crea el permiso con un `Id` nuevo; el que se envíe se ignora. Un permiso recién creado no tiene
        /// módulos ni roles.
        /// </remarks>
        [HttpPost]
        [Route("Insert")]
        public int InsertUser(PermissionE item)
        {
            return _permissionCommand.Insert(item);
        }

        /// <summary>Agregar un módulo a un permiso</summary>
        /// <remarks>
        /// Une un permiso con un módulo e indica si permite leer (`CanRead`) y modificar (`CanWrite`). El `Id`
        /// lo asigna el API.
        /// </remarks>
        [HttpPost]
        [Route("InsertPermissionModule")]
        public int InsertPermissionModule(PermissionModuleE item)
        {
            return _permissionCommand.InsertPermissionModule(item);
        }

        /// <summary>Dar un permiso a un rol</summary>
        /// <remarks>
        /// Une un permiso con un rol. El `Id` lo asigna el API. No revisa si ya estaba asignado; consulte antes
        /// `Permissions/GetRolesWithOutPermission`.
        /// </remarks>
        [HttpPost]
        [Route("InsertPermissionRole")]
        public int InsertPermissionRole(PermissionRoleE item)
        {
            return _permissionCommand.InsertPermissionRole(item);
        }

        /// <summary>Dar o quitar a un rol el acceso a un módulo</summary>
        /// <remarks>
        /// El valor de `Type` decide la acción:
        ///
        /// - `1`: da el acceso.
        /// - `0`: lo quita.
        ///
        /// El usuario ve el cambio cuando vuelve a iniciar sesión.
        /// </remarks>
        [HttpPost]
        [Route("ManageModuleRole")]
        public bool ManageModuleRole(ModuleRoleAccess item)
        {
            return _permissionCommand.ManageModuleRole(item);
        }

        /// <summary>Listar los roles que no tienen un permiso</summary>
        /// <remarks>
        /// Sirve para ofrecer solo los roles a los que todavía se les puede asignar.
        /// </remarks>
        [HttpGet]
        [Route("GetRolesWithOutPermission/{permissionId}")]
        public async Task<List<AspNetWithOutRolE>> GetRolesWithOutPermission(string permissionId)
        {
            return await _permissionsQueries.GetRolesWithOutPermission(permissionId);
        }

        /// <summary>Quitar un permiso a un rol</summary>
        /// <remarks>
        /// Recibe el `Id` de la asignación, no el del permiso ni el del rol. Devuelve `0` si no existía. Aunque
        /// usa `POST`, borra.
        /// </remarks>
        [HttpPost]
        [Route("DeletePermissionRole/{id}")]
        public int DeletePermissionRole(string id)
        {
            return _permissionCommand.DeletePermissionRole(id);
        }
    }
}
