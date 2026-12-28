using Seguridad.Database;
using Seguridad.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Service.Commands
{
    public interface IApplicationConfigCommand
    {
        int Insert(ApplicationConfigE item);
        bool Delete(Guid id);
        bool Update(ApplicationConfigE item);
    }
    public class ApplicationConfigCommand : IApplicationConfigCommand
    {
        private readonly ApplicationDbContext _context;

        public ApplicationConfigCommand(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public int Insert(ApplicationConfigE item)
        {
            int result = 0;
            try
            {
                item.IDApplicationConfig = Guid.NewGuid();
                item.IDApplication = Guid.Parse("1F5C5E18-8A03-4EB9-8B74-9F9AEB75C972");
                _context.ApplicationsConfig.Add(item);
                result = _context.SaveChanges();
            }
            catch (Exception ex)
            {
                result = -1;
                throw new Exception(ex.Message);
            }
            return result;
        }

        public bool Delete(Guid id)
        {
            bool result = false;
            try
            {
                ApplicationConfigE model = _context.ApplicationsConfig.Find(id);

                if (model != null)
                {
                    _context.ApplicationsConfig.Remove(model);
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

        public bool Update(ApplicationConfigE item)
        {
            bool result = false;
            try
            {
                ApplicationConfigE model = _context.ApplicationsConfig.Find(item.IDApplicationConfig);

                if (model != null)
                {
                    model.NameApplicationConfig = item.NameApplicationConfig;
                    model.UserApplicationsConfigApi = item.UserApplicationsConfigApi;
                    model.PwdApplicationsConfigAPI = item.PwdApplicationsConfigAPI;
                    model.APIKeyApplicationsConfig = item.APIKeyApplicationsConfig;
                    model.UrlApi = item.UrlApi;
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
