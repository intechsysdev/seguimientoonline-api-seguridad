    using Seguridad.Database;
using Seguridad.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Service.Commands
{
    public interface ITenantCommand
    {

        int Insert(TenantE item);
        bool Delete(Guid tenant);
        bool Update(TenantE item);
    }
    public class TenantCommand : ITenantCommand
    {
        private readonly ApplicationDbContext _context;

        public TenantCommand(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public int Insert(TenantE item)
        {
            int result = 0;
            try
            {
                item.IDTenant = Guid.NewGuid();
                item.IDApplication = Guid.Parse("1F5C5E18-8A03-4EB9-8B74-9F9AEB75C972");
                item.NameTenant = item.IDCompanyTenant;
                _context.Tenants.Add(item);
                result = _context.SaveChanges();
            }
            catch (Exception ex)
            {
                result = -1;
                throw new Exception(ex.Message);
            }
            return result;
        }

        public bool Delete(Guid tenant)
        {
            bool result = false;
            try
            {
                TenantE model = _context.Tenants.Find(tenant);

                if (model != null)
                {
                    _context.Tenants.Remove(model);
                    _context.SaveChanges();
                }

                result = true;
            }
            catch (Exception ex)
            {
                result = false;
                throw new Exception(ex.Message);
            }
            return result;
        }

        public bool Update(TenantE item)
        {
            bool result = false;
            try
            {
                TenantE model = _context.Tenants.Find(item.IDTenant);

                if (model != null)
                {
                    model.NameTenant = item.NameTenant;
                    model.IDCompanyTenant = item.IDCompanyTenant;
                    model.NameCompanyTenant = item.NameCompanyTenant;
                    model.APIUrlTenant = item.APIUrlTenant;
                    model.UserAPITenant = item.UserAPITenant;
                    model.PwdAPITenant = item.PwdAPITenant;
                    model.TimeZone = item.TimeZone;
                    _context.SaveChanges();
                }

                result = true;
            }
            catch (Exception ex)
            {
                result = false;
                throw new Exception(ex.Message);
            }
            return result;
        }

    }
}
