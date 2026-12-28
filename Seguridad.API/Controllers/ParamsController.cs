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

        [HttpGet]
        [Route("GetById/{id}")]
        public async Task<ParamE> GetById(int id)
        {
            return await _paramQueries.GetById(id);
        }

        [HttpPut]
        [Route("SetSyncDate/{id}")]
        public bool SetSyncDate(int id)
        {
            return  _paramCommand.SetSyncDate(id);
        }
    }
}
