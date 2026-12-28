using Seguridad.Database;
using Seguridad.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Service.Commands
{
    public interface IParamCommand {
        bool SetSyncDate(int id);
    }
    public class ParamCommand : IParamCommand
    {
        private readonly ApplicationDbContext _context;

        public ParamCommand(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public bool SetSyncDate(int id)
        {
            bool result = false;
            try
            {
                ParamE itemUpdate = _context.Params.Find(id);

                if (itemUpdate != null)
                {
                    itemUpdate.ParamValue = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.000");
                    _context.SaveChanges();
                    result = true;
                }
                else
                {
                    result = false;
                }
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
