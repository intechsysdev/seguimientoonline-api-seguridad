using Seguridad.Database;
using Seguridad.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Service.Commands
{
    public interface IProfileCommand {
        int Insert(ProfileE item);
        bool Delete(int id);
        bool Update(ProfileE item);
    }
    public class ProfileCommand : IProfileCommand
    {
        private readonly ApplicationDbContext _context;

        public ProfileCommand(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public int Insert(ProfileE item)
        {
            int result = 0;
            try
            {
                _context.Profiles.Add(item);
                result = _context.SaveChanges();
            }
            catch (Exception ex)
            {
                
                result = -1;
                throw new Exception(ex.Message);
            }
            return result;
        }

        public bool Delete(int id)
        {
            bool result = false;
            try
            {
                ProfileE item = _context.Profiles.Find(id);

                if (item != null)
                {
                    _context.Profiles.Remove(item);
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

        public bool Update(ProfileE item)
        {
            bool result = false;
            try
            {
                ProfileE itemUpdate = _context.Profiles.Find(item.IDProfile);

                if (itemUpdate != null)
                {
                    itemUpdate.NameProfile = item.NameProfile;
                    itemUpdate.ParentProfileId = item.ParentProfileId;
                    itemUpdate.PathProfile = item.PathProfile;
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
