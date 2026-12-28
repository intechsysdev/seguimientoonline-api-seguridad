using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Seguridad.Database;
using Seguridad.Models.Dto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Service.Queries
{
    public interface IUserTenantQueries {
        Task<List<UserTenantDto>> GetListByTenant(string tenant);
        Task<List<TenantDto>> GetListByUser(string userId);
    }
    public class UserTenantQueries : IUserTenantQueries
    {
        private readonly ApplicationDbContext _context;

        public UserTenantQueries(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<UserTenantDto>> GetListByTenant(string tenant) {
            List<UserTenantDto> lstUsersTenant = null;
            try
            {

                lstUsersTenant = await _context.UserTenantDtos.FromSqlRaw("GetListUserByTenant @Tenant ",
                    new SqlParameter("Tenant", tenant)).ToListAsync();

            }
            catch (Exception ex)
            {

                throw new Exception(ex.Message);
            }
            return lstUsersTenant;
        }

        public async Task<List<TenantDto>> GetListByUser(string userId)
        {
            List<TenantDto> lstUsersTenant = null;
            try
            {

                lstUsersTenant = await _context.TenantDtos.FromSqlRaw("GetListTenantsByUser @UserId ",
                    new SqlParameter("UserId", userId)).ToListAsync();

            }
            catch (Exception ex)
            {

                throw new Exception(ex.Message);
            }
            return lstUsersTenant;
        }



    }
}

