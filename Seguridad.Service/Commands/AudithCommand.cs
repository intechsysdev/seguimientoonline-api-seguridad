using Seguridad.Database;
using Seguridad.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace Seguridad.Service.Commands
{
    public interface IAudithCommand
    {
        int Insert(AudithE item);
        List<AudithE> List();

    }
    public class AudithCommand : IAudithCommand
    {
        private readonly ApplicationDbContext _context;

        public AudithCommand(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public int Insert(AudithE item)
        {
            int result = 0;
            try
            {
                item.CreatedDate = DateTime.Now;
                _context.Audiths.Add(item);
                result = _context.SaveChanges();
            }
            catch (Exception ex)
            {
                result = -1;
                throw new Exception(ex.Message);
            }
            return result;
        }

        public List<AudithE> List()
        {
            return _context.Audiths.ToList();
        }
    }
}
