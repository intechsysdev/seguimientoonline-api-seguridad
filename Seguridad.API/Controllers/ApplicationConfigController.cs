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
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.API.Controllers
{
    /// <summary>Datos de conexión de los servicios externos y configuración que descarga la app EVA.</summary>
    [Authorize]
    [Route("api/v1/[controller]")]
    [ApiController]
    public class ApplicationConfigController : ControllerBase
    {
        IApplicationConfigQueries _applicationConfigQueries;
        IApplicationConfigCommand _applicationConfigCommand;

        public ApplicationConfigController(IApplicationConfigQueries applicationConfigQueries, IApplicationConfigCommand applicationConfigCommand)
        {
            _applicationConfigQueries = applicationConfigQueries;
            _applicationConfigCommand = applicationConfigCommand;
        }

        /// <summary>Agregar un servicio externo</summary>
        /// <remarks>
        /// Guarda el nombre, la dirección y las credenciales de un servicio que usa el portal. El identificador
        /// lo asigna el API.
        /// </remarks>
        [HttpPost]
        [Route("Insert")]
        public int Insert(ApplicationConfigE item)
        {
            return _applicationConfigCommand.Insert(item);
        }

        /// <summary>Eliminar un servicio externo</summary>
        /// <remarks>
        /// Borra la configuración. Devuelve `true` aunque no exista. No se puede deshacer.
        /// </remarks>
        [HttpDelete]
        [Route("Delete/{id}")]
        public bool DeleteUser(Guid id)
        {
            return _applicationConfigCommand.Delete(id);
        }

        /// <summary>Actualizar un servicio externo</summary>
        /// <remarks>
        /// Reemplaza todos los datos. Envíe todos los campos: los que falten quedan vacíos. Devuelve `true`
        /// aunque no exista.
        /// </remarks>
        [HttpPut]
        [Route("Update")]
        public bool Update(ApplicationConfigE item)
        {
            return _applicationConfigCommand.Update(item);
        }

        /// <summary>Listar los servicios externos</summary>
        /// <remarks>
        /// Devuelve la configuración de todos los servicios. Contiene credenciales: no la muestre ni la guarde
        /// en registros.
        /// </remarks>
        [HttpGet]
        [Route("GetList")]
        public async Task<List<ApplicationConfigE>> GetList()
        {
            return await _applicationConfigQueries.GetList();
        }

        /// <summary>Consultar un servicio externo</summary>
        /// <remarks>
        /// Devuelve la configuración de un servicio por su identificador. Responde 204 si no existe.
        /// </remarks>
        [HttpGet]
        [Route("GetDetail/{id}")]
        public async Task<ApplicationConfigE> GetDetail(Guid id)
        {
            return await _applicationConfigQueries.GetDetail(id);
        }

        /// <summary>Consultar un servicio externo por nombre</summary>
        /// <remarks>
        /// Devuelve la configuración del servicio que tiene ese nombre. Responde 204 si no existe.
        /// </remarks>
        [AllowAnonymous]
        [HttpGet]
        [Route("GetValueByName/{name}")]
        public async Task<ApplicationConfigDto> GetValueByName(string name)
        {
            return await _applicationConfigQueries.GetValueByName(name);
        }

        /// <summary>Descargar los parámetros de una compañía</summary>
        /// <remarks>
        /// Es lo que descarga la app EVA para configurarse. Devuelve un objeto con un campo por parámetro, por
        /// ejemplo `"SERVIDOR": "…"`.
        ///
        /// Con `isProd` en `true` trae el servidor de producción y con `false`, el de pruebas. No incluye los
        /// parámetros privados. Si la compañía no existe, responde 500.
        /// </remarks>
        [AllowAnonymous]
        [HttpGet]
        [Route("GetSettingsCompany/{name}/isProd/{isProd}")]
        public async Task<Dictionary<string, string>> GetSettingsCompany(string name,bool isProd = false)
        {
            List<SettingsCompanyE> lst = await _applicationConfigQueries.GetSettingsCompany(name, isProd);

            string servidor = lst.Where(X => X.ConfigName == "SERVIDOR").FirstOrDefault().Value;
            foreach (var item in lst)
            {
                if(item.ConfigName == "SERVIDOR")
                {
                    item.Value = item.Value.Split(";")[0];
                }
            }
            string encodedCredentials = Convert.ToBase64String(Encoding.UTF8.GetBytes(servidor.Split(";")[1]));
            var settingsDictionary = lst.ToDictionary(item => item.ConfigName, item => item.Value);
            settingsDictionary.Add("EVAAPI", encodedCredentials);
            
            return settingsDictionary;
        }

    }
}
