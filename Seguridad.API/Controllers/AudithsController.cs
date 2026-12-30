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
    /// <summary>Registro de lo que hacen los usuarios en el portal.</summary>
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

        /// <summary>Registrar una acción</summary>
        /// <remarks>
        /// Guarda quién (`UserName`) hizo qué (`Module`). La fecha la pone el servidor.
        /// </remarks>
        [HttpPost]
        [Route("Insert")]
        public int Insert(AudithE item)
        {
            return _audithCommand.Insert(item);
        }

        /// <summary>Consultar la auditoría</summary>
        /// <remarks>
        /// Filtra por usuarios, por fechas o por ambos.
        ///
        /// - `Usuarios`: nombres de usuario. Envíe `[]` para traerlos todos.
        /// - `FecIni` y `FecFin`: solo filtran si se envían las dos. Para incluir todo el último día, envíe la hora: `2026-12-29T23:59:59`.
        ///
        /// Sin filtros devuelve el registro completo, que puede ser muy grande.
        /// </remarks>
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
