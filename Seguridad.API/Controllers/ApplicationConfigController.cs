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

        [HttpPost]
        [Route("Insert")]
        public int Insert(ApplicationConfigE item)
        {
            return _applicationConfigCommand.Insert(item);
        }

        [HttpDelete]
        [Route("Delete/{id}")]
        public bool DeleteUser(Guid id)
        {
            return _applicationConfigCommand.Delete(id);
        }

        [HttpPut]
        [Route("Update")]
        public bool Update(ApplicationConfigE item)
        {
            return _applicationConfigCommand.Update(item);
        }

        [HttpGet]
        [Route("GetList")]
        public async Task<List<ApplicationConfigE>> GetList()
        {
            return await _applicationConfigQueries.GetList();
        }

        [HttpGet]
        [Route("GetDetail/{id}")]
        public async Task<ApplicationConfigE> GetDetail(Guid id)
        {
            return await _applicationConfigQueries.GetDetail(id);
        }

        [AllowAnonymous]
        [HttpGet]
        [Route("GetValueByName/{name}")]
        public async Task<ApplicationConfigDto> GetValueByName(string name)
        {
            return await _applicationConfigQueries.GetValueByName(name);
        }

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
