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
    public interface IProfileQueries {
        Task<ProfileE> GetById(int id);
        Task<List<ProfileE>> GetList();
        Task<List<UserProfileE>> GetListByUserId(string userId);
        
    }
    public class ProfileQueries : IProfileQueries
    {
        private readonly ApplicationDbContext _context;

        public ProfileQueries(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<ProfileE> GetById(int id)
        {
            ProfileE lstUsersTenant = null;
            try
            {
                lstUsersTenant = await _context.Profiles.FindAsync(id);

            }
            catch (Exception ex)
            {

                throw new Exception(ex.Message);
            }
            return lstUsersTenant;
        }

        public async Task<List<UserProfileE>> GetListByUserId(string userId)
        {
            List<UserProfileE> lstUsersTenant = null;
            try
            {
                lstUsersTenant = await _context.UsersProfiles.Where(x=> x.UserId == userId).ToListAsync();

            }
            catch (Exception ex)
            {

                throw new Exception(ex.Message);
            }
            return lstUsersTenant;
        }

        public async Task<List<ProfileE>> GetList()
        {
            List<ProfileE> lstUsersTenant = null;
            try
            {
                lstUsersTenant = await _context.Profiles.ToListAsync();

            }
            catch (Exception ex)
            {

                throw new Exception(ex.Message);
            }
            return lstUsersTenant;
        }

    }
}
