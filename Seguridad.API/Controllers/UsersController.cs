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

        [HttpGet]
        [Route("GetById/{user}")]
        public async Task<AspNetUserE> GetById(string user)
        {
            return await _userQueries.GetById(user);
        }

        [HttpGet]
        [Route("GetPhotoByEmail/{email}")]
        public async Task<UserPhotoDto> GetPhotoByEmail(string email)
        {
            return await _userQueries.GetPhotoByEmail(email);
        }

        [HttpGet]
        [Route("GetList")]
        public async Task<List<AspNetUserE>> GetList()
        {
            return await _userQueries.GetList();
        }

        [HttpPost]
        [Route("InsertAssignments")]
        public int InsertAssignments(List<UserAssignmentE> items)
        {
            return _userCommand.InsertAssignments(items);
        }

        [HttpDelete]
        [Route("Delete/{id}")]
        public bool Delete(string id)
        {
            return _userCommand.Delete(id);
        }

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

        [HttpGet]
        [Route("GetUserAssignments/{user}/{cmpy}")]
        public async Task<List<UserAssigmentDto>> GetUserAssignments(string user, string cmpy)
        {
            return await _userQueries.GetUserAssignments(user, cmpy);
        }

        [HttpDelete]
        [Route("DeleteAssigment/{cmpy}/{codUsu}/{userId}")]
        public bool DeleteAssigment(string cmpy, string codUsu, string userId)
        {
            return _userCommand.DeleteAssignments(cmpy, codUsu, userId);
        }

        [HttpGet]
        [AllowAnonymous]
        [Route("GetListRoles")]
        public IQueryable<IdentityRole> GetListRoles()
        {
            return _userQueries.GetListRoles();
        }

        [HttpPut]
        [Route("UpdatePhoto")]
        public bool UpdatePhoto(UserPhotoDto item)
        {
            return _userCommand.UpdatePhoto(item);
        }

        [HttpGet]
        [AllowAnonymous]
        [Route("GetModulesByRole")]
        public async Task<List<ModuleRoleDto>> GetModulesByRole(string role)
        {
            return await _userQueries.GetModulesByRole(role);
        }


    }
}
