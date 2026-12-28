using Microsoft.EntityFrameworkCore;
using Seguridad.Database;
using Seguridad.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Service.Queries
{
    public interface ITenantQueries {
        Task<List<TenantE>> GetList();
        Task<TenantE> GetDetail(Guid tenantId);
        Task<TenantE> GetDetailByCountry(string country_code);
    }
    public class TenantQueries : ITenantQueries
    {
        private readonly ApplicationDbContext _context;

        public TenantQueries(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<TenantE>> GetList()
        {
            List<TenantE> lstUsersTenant = null;
            try
            {

                lstUsersTenant = await _context.Tenants.ToListAsync();

            }
            catch (Exception ex)
            {

                throw new Exception(ex.Message);
            }
            return lstUsersTenant;
        }

        public async Task<TenantE> GetDetail(Guid tenantId)
        {
            TenantE model = null;
            try
            {

                model = await _context.Tenants.FindAsync(tenantId);

            }
            catch (Exception ex)
            {

                throw new Exception(ex.Message);
            }
            return model;
        }


        public async Task<TenantE> GetDetailByCountry(string country_code)
        {
            TenantE model = null;
            try
            {

                model = await _context.Tenants.Where(x =>x.CountryCode == country_code).FirstOrDefaultAsync();

            }
            catch (Exception ex)
            {

                throw new Exception(ex.Message);
            }
            return model;
        }
    }
}
