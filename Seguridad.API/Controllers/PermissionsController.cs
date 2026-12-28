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

        [HttpGet]
        [Route("GetList")]
        public async Task<List<PermissionE>> GetList()
        {
            return await _permissionsQueries.GetList();
        }

        [HttpGet]
        [Route("GetModulesList")]
        public async Task<List<ModuleE>> GetModulesList()
        {
            return await _permissionsQueries.GetModulesList();
        }

        

        [HttpGet]
        [Route("GetRolesByPermissionList/{permissionId}")]
        public async Task<List<PermissionRoleAssigmentE>> GetRolesByPermissionList(string permissionId)
        {
            return await _permissionsQueries.GetRolesByPermissionList(permissionId);
        }

        [HttpPost]
        [Route("Insert")]
        public int InsertUser(PermissionE item)
        {
            return _permissionCommand.Insert(item);
        }

        [HttpPost]
        [Route("InsertPermissionModule")]
        public int InsertPermissionModule(PermissionModuleE item)
        {
            return _permissionCommand.InsertPermissionModule(item);
        }

        [HttpPost]
        [Route("InsertPermissionRole")]
        public int InsertPermissionRole(PermissionRoleE item)
        {
            return _permissionCommand.InsertPermissionRole(item);
        }

        [HttpPost]
        [Route("ManageModuleRole")]
        public bool ManageModuleRole(ModuleRoleAccess item)
        {
            return _permissionCommand.ManageModuleRole(item);
        }

        [HttpGet]
        [Route("GetRolesWithOutPermission/{permissionId}")]
        public async Task<List<AspNetWithOutRolE>> GetRolesWithOutPermission(string permissionId)
        {
            return await _permissionsQueries.GetRolesWithOutPermission(permissionId);
        }

        [HttpPost]
        [Route("DeletePermissionRole/{id}")]
        public int DeletePermissionRole(string id)
        {
            return _permissionCommand.DeletePermissionRole(id);
        }
    }
}
