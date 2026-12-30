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

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace Seguridad.API.Controllers
{
    /// <summary>Usuarios del portal: datos, foto, compañías, perfiles y vendedores a su cargo.</summary>
    [Authorize]
    [Route("api/v1/[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {

        IUserQueries _userQueries;
        IUserCommand _userCommand;
        IUserTenantCommand _userTenant;
        public UsersController(IUserQueries userQueries, IUserCommand userCommand, IUserTenantCommand userTenant)
        {
            _userQueries = userQueries;
            _userCommand = userCommand;
            _userTenant = userTenant;
        }

        /// <summary>Consultar un usuario</summary>
        /// <remarks>
        /// Devuelve los datos de un usuario por su identificador. Responde 204 si no existe.
        /// </remarks>
        [HttpGet]
        [Route("GetById/{user}")]
        public async Task<AspNetUserE> GetById(string user)
        {
            return await _userQueries.GetById(user);
        }

        /// <summary>Consultar la foto de un usuario</summary>
        /// <remarks>
        /// Devuelve la foto de perfil y el `ID` con el que se actualiza en `Users/UpdatePhoto`. Responde 204 si
        /// no encuentra el correo.
        /// </remarks>
        [HttpGet]
        [Route("GetPhotoByEmail/{email}")]
        public async Task<UserPhotoDto> GetPhotoByEmail(string email)
        {
            return await _userQueries.GetPhotoByEmail(email);
        }

        /// <summary>Listar los usuarios</summary>
        /// <remarks>
        /// Devuelve todos los usuarios del portal con sus datos, su compañía y su rol. No recibe parámetros.
        /// </remarks>
        [HttpGet]
        [Route("GetList")]
        public async Task<List<AspNetUserE>> GetList()
        {
            return await _userQueries.GetList();
        }

        /// <summary>Asignar vendedores a un usuario</summary>
        /// <remarks>
        /// Guarda una lista de asignaciones: cada una une a un usuario del portal (`UserId`) con un vendedor de
        /// EVA (`rusu_cmpy` y `rusu_codusu`). Con ellas el portal sabe a qué vendedores puede ver un
        /// supervisor.
        ///
        /// No revisa si la asignación ya existía. Devuelve cuántas guardó.
        /// </remarks>
        [HttpPost]
        [Route("InsertAssignments")]
        public int InsertAssignments(List<UserAssignmentE> items)
        {
            return _userCommand.InsertAssignments(items);
        }

        /// <summary>Eliminar un usuario</summary>
        /// <remarks>
        /// Borra el usuario del portal. No se puede deshacer.
        /// </remarks>
        [HttpDelete]
        [Route("Delete/{id}")]
        public bool Delete(string id)
        {
            return _userCommand.Delete(id);
        }

        /// <summary>Actualizar un usuario</summary>
        /// <remarks>
        /// Actualiza los datos y deja al usuario **exactamente** con las compañías y los perfiles que se
        /// envían:
        ///
        /// - `Tenant`: agrega las que falten y quita las que no estén en la lista. Envíe siempre al menos una; con la lista vacía falla.
        /// - `Profiles`: reemplaza todos los perfiles anteriores. Con `[]` queda sin perfiles.
        ///
        /// No cambia la clave. Para eso está `Auth/ChangedPassword`.
        /// </remarks>
        [HttpPut]
        [Route("Update")]
        public bool Update(UserViewModel item)
        {
            _userTenant.DeleteProfile(item.Id);
            if (item.Tenant != null)
            {
                _userTenant.DeleteTenant(item.Id, item.Tenant);
            }

            if (item.Profiles != null)
            {
                for (int i = 0; i < item.Profiles.Length; i++)
                {
                    UserProfileE userProfiles = new UserProfileE()
                    {
                        UserId = item.Id,
                        IDProfile = item.Profiles[i]
                    };
                    _userTenant.InsertProfile(userProfiles);
                }
            }


            return _userCommand.Update(item);
        }

        /// <summary>Consultar los vendedores asignados a un usuario</summary>
        /// <remarks>
        /// Devuelve los vendedores de EVA que tiene a cargo el usuario en una compañía.
        /// </remarks>
        [HttpGet]
        [Route("GetUserAssignments/{user}/{cmpy}")]
        public async Task<List<UserAssigmentDto>> GetUserAssignments(string user, string cmpy)
        {
            return await _userQueries.GetUserAssignments(user, cmpy);
        }

        /// <summary>Quitar un vendedor asignado</summary>
        /// <remarks>
        /// Quita al usuario la asignación de un vendedor. No borra al vendedor ni al usuario.
        /// </remarks>
        [HttpDelete]
        [Route("DeleteAssigment/{cmpy}/{codUsu}/{userId}")]
        public bool DeleteAssigment(string cmpy, string codUsu, string userId)
        {
            return _userCommand.DeleteAssignments(cmpy, codUsu, userId);
        }

        /// <summary>Listar los roles</summary>
        /// <remarks>
        /// Devuelve los roles que se pueden asignar a un usuario. No recibe parámetros.
        /// </remarks>
        [HttpGet]
        [AllowAnonymous]
        [Route("GetListRoles")]
        public IQueryable<IdentityRole> GetListRoles()
        {
            return _userQueries.GetListRoles();
        }

        /// <summary>Cambiar la foto de un usuario</summary>
        /// <remarks>
        /// Reemplaza la foto de perfil. `ID` es el que devuelve `Users/GetPhotoByEmail`.
        /// </remarks>
        [HttpPut]
        [Route("UpdatePhoto")]
        public bool UpdatePhoto(UserPhotoDto item)
        {
            return _userCommand.UpdatePhoto(item);
        }

        /// <summary>Consultar los módulos de un rol</summary>
        /// <remarks>
        /// Devuelve los nombres de los módulos que puede abrir el rol. El portal los muestra al administrar los
        /// roles; el menú se arma con los que devuelve `Auth/Login`.
        /// </remarks>
        [HttpGet]
        [AllowAnonymous]
        [Route("GetModulesByRole")]
        public async Task<List<ModuleRoleDto>> GetModulesByRole(string role)
        {
            return await _userQueries.GetModulesByRole(role);
        }


    }
}
