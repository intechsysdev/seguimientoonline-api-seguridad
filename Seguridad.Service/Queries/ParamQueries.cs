using Seguridad.Database;
using Seguridad.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Service.Queries
{
    public interface IParamQueries
    {
        Task<ParamE> GetById(int id);
    }
    public class ParamQueries : IParamQueries
    {
        private readonly ApplicationDbContext _context;

        public ParamQueries(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<ParamE> GetById(int id)
        {
            ParamE item = null;
            try
            {
                item = await _context.Params.FindAsync(id);

            }
            catch (Exception ex)
            {

                throw new Exception(ex.Message);
            }
            return item;
        }
    }
}
