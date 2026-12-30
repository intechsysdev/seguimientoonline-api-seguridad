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
    /// <summary>Valores sueltos que usa el portal.</summary>
    [Authorize]
    [Route("api/v1/[controller]")]
    [ApiController]
    public class ParamsController : ControllerBase
    {
        IParamQueries _paramQueries;
        IParamCommand _paramCommand;
        public ParamsController(IParamQueries paramQueries, IParamCommand paramCommand)
        {
            _paramQueries = paramQueries;
            _paramCommand = paramCommand;
        }

        /// <summary>Consultar un valor</summary>
        /// <remarks>
        /// Devuelve el valor en `ParamValue`. Por ejemplo, el `2` es la distancia máxima, en metros, para
        /// considerar presencial una visita. Responde 204 si no existe.
        /// </remarks>
        [HttpGet]
        [Route("GetById/{id}")]
        public async Task<ParamE> GetById(int id)
        {
            return await _paramQueries.GetById(id);
        }

        /// <summary>Marcar la fecha de sincronización</summary>
        /// <remarks>
        /// Guarda la fecha y la hora actuales del servidor en el valor indicado. Devuelve `false` si no existe.
        ///
        /// Reemplaza lo que hubiera, así que úselo solo con los que guardan una fecha.
        /// </remarks>
        [HttpPut]
        [Route("SetSyncDate/{id}")]
        public bool SetSyncDate(int id)
        {
            return  _paramCommand.SetSyncDate(id);
        }
    }
}
