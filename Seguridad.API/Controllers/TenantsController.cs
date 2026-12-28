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
using System.Threading.Tasks;

namespace Seguridad.API.Controllers
{
    [Authorize]
    [Route("api/v1/[controller]")]
    [ApiController]
    public class TenantsController : ControllerBase
    {
        IUserTenantCommand _userTenant;
        IUserTenantQueries _userTenantQueries;
        
        ITenantQueries _tenantQueries;
        ITenantCommand _tenantCommand;
        public TenantsController(IUserTenantCommand userTenant, IUserTenantQueries userTenantQueries,
            ITenantQueries tenantQueries, ITenantCommand tenantCommand)
        {
            _userTenant = userTenant;
            _userTenantQueries = userTenantQueries;
            _tenantQueries = tenantQueries;
            _tenantCommand = tenantCommand;
        }

        [HttpPost]
        [Route("InsertUser")]
        public int InsertUser(UserTenantE item)
        {
            return _userTenant.Insert(item);
        }

        [HttpDelete]
        [Route("DeleteUser")]
        public bool DeleteUser(UserTenantE item)
        {
            return _userTenant.Delete(item);
        }

        [AllowAnonymous]
        [HttpGet]
        [Route("GetListByTenant/{tenant}")]
        public async Task<List<UserTenantDto>> GetListByTenant(string tenant)
        {
            return await _userTenantQueries.GetListByTenant(tenant);
        }

        [HttpGet]
        [Route("GetList")]
        public async Task<List<TenantE>> GetList()
        {
            return await _tenantQueries.GetList();
        }

        [HttpGet]
        [Route("GetDetail/{tenant}")]
        public async Task<TenantE> GetDetail(Guid tenant)
        {
            return await _tenantQueries.GetDetail(tenant);
        }

        [HttpPost]
        [Route("Insert")]
        public int Insert(TenantE item)
        {
            return _tenantCommand.Insert(item);
        }

        [HttpPut]
        [Route("Update")]
        public bool Update(TenantE item)
        {
            return _tenantCommand.Update(item);
        }

        [HttpDelete]
        [Route("Delete/{tenantId}")]
        public bool Delete(Guid tenantId)
        {
            return _tenantCommand.Delete(tenantId);
        }

        [HttpPost]
        [Route("InsertUserTenant")]
        public int InsertUserTenant(UserTenantE item)
        {
            return _userTenant.Insert(item);
        }

        [HttpPost]
        [Route("DeleteUserTenant")]
        public bool DeleteUserTenant(UserTenantE item)
        {
            return _userTenant.Delete(item);
        }

        [HttpGet]
        [Route("GetListByUser/{userid}")]
        public async Task<List<TenantDto>> GetListByUser(string userid)
        {
            return await _userTenantQueries.GetListByUser(userid);
        }

        [HttpDelete]
        [Route("AssignmentCompany/{tenantId}/{userId}")]
        public bool AssignmentCompany(string tenantId, string userId)
        {
            return _userTenant.AssignmentCompany(tenantId, userId);
        }

    }
}
