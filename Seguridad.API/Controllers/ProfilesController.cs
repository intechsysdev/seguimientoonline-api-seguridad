using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Seguridad.Models;
using Seguridad.Service.Commands;
using Seguridad.Service.Queries;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Seguridad.API.Controllers
{
    /// <summary>Perfiles que agrupan a los usuarios del portal, con su jerarquía.</summary>
    [Route("api/v1/[controller]")]
    [ApiController]
    [Authorize]
    public class ProfilesController : ControllerBase
    {
        IProfileQueries _profileQueries;
        IProfileCommand _profileCommand;
        public ProfilesController(IProfileQueries profileQueries, IProfileCommand profileCommand)
        {
            _profileQueries = profileQueries;
            _profileCommand = profileCommand;
        }

        /// <summary>Consultar un perfil</summary>
        /// <remarks>
        /// Devuelve un perfil por su número. Responde 204 si no existe.
        /// </remarks>
        [HttpGet]
        [Route("GetById/{id}")]
        public async Task<ProfileE> GetById(int id)
        {
            return await _profileQueries.GetById(id);
        }

        /// <summary>Listar los perfiles</summary>
        /// <remarks>
        /// Devuelve todos los perfiles. `ParentProfileId` indica de cuál depende cada uno.
        /// </remarks>
        [HttpGet]
        [Route("GetList")]
        public async Task<List<ProfileE>> GetList()
        {
            return await _profileQueries.GetList();
        }

        /// <summary>Consultar los perfiles de un usuario</summary>
        /// <remarks>
        /// Devuelve los números de los perfiles asignados al usuario.
        /// </remarks>
        [HttpGet]
        [Route("GetListByUserId/{userId}")]
        public async Task<List<UserProfileE>> GetListByUserId(string userId)
        {
            return await _profileQueries.GetListByUserId(userId);
        }

        /// <summary>Crear un perfil</summary>
        /// <remarks>
        /// El número del perfil lo asigna la base de datos.
        /// </remarks>
        [HttpPost]
        [Route("Insert")]
        public int Insert(ProfileE item)
        {
            return _profileCommand.Insert(item);
        }

        /// <summary>Eliminar un perfil</summary>
        /// <remarks>
        /// Devuelve `false` si el perfil no existe. No se puede deshacer.
        /// </remarks>
        [HttpDelete]
        [Route("Delete/{id}")]
        public bool Delete(int id)
        {
            return _profileCommand.Delete(id);
        }

        /// <summary>Actualizar un perfil</summary>
        /// <remarks>
        /// Cambia el nombre, el perfil del que depende y su ruta. Devuelve `false` si no existe.
        /// </remarks>
        [HttpPut]
        [Route("Update")]
        public bool Update(ProfileE item)
        {
            return _profileCommand.Update(item);
        }

    }
}
