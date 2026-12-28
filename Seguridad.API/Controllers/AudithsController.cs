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
    public class AudithsController : ControllerBase
    {
        IAudithCommand _audithCommand;

        public AudithsController(IAudithCommand audithCommand)
        {
            _audithCommand = audithCommand;
        }

        [HttpPost]
        [Route("Insert")]
        public int Insert(AudithE item)
        {
            return _audithCommand.Insert(item);
        }

        [HttpPost]
        [Route("List")]
        public List<AudithE> List([FromBody] FilterAudith item)
        {
            List<AudithE> itemList = _audithCommand.List();

            if (item.Usuarios.Length > 0)
            {
                itemList = itemList.Where(x => item.Usuarios.Contains(x.UserName)).ToList();
            }

            if(item.FecIni != null && item.FecFin != null)
            {
                itemList = itemList.Where(x => x.CreatedDate >= item.FecIni && x.CreatedDate <= item.FecFin).ToList();
            }

            return itemList;
        }
    }
}
