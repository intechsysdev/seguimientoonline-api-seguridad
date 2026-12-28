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

        [HttpGet]
        [Route("GetById/{id}")]
        public async Task<ProfileE> GetById(int id)
        {
            return await _profileQueries.GetById(id);
        }

        [HttpGet]
        [Route("GetList")]
        public async Task<List<ProfileE>> GetList()
        {
            return await _profileQueries.GetList();
        }

        [HttpGet]
        [Route("GetListByUserId/{userId}")]
        public async Task<List<UserProfileE>> GetListByUserId(string userId)
        {
            return await _profileQueries.GetListByUserId(userId);
        }

        [HttpPost]
        [Route("Insert")]
        public int Insert(ProfileE item)
        {
            return _profileCommand.Insert(item);
        }

        [HttpDelete]
        [Route("Delete/{id}")]
        public bool Delete(int id)
        {
            return _profileCommand.Delete(id);
        }

        [HttpPut]
        [Route("Update")]
        public bool Update(ProfileE item)
        {
            return _profileCommand.Update(item);
        }

    }
}
