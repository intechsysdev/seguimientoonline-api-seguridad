using Microsoft.Data.SqlClient;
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
    public interface IPermissionQueries
    {
        Task<List<PermissionE>> GetList();
        Task<List<ModuleE>> GetModulesList();
        Task<List<PermissionRoleAssigmentE>> GetRolesByPermissionList(string permissionId);
        Task<List<AspNetWithOutRolE>> GetRolesWithOutPermission(string permissionId);

    }
    public class PermissionQueries : IPermissionQueries
    {
        private readonly ApplicationDbContext _context;

        public PermissionQueries(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<PermissionE>> GetList()
        {
            List<PermissionE> lst = null;
            try
            {
                lst = await _context.AspNetPermissions.ToListAsync();
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
            return lst;
        }

        public async Task<List<ModuleE>> GetModulesList()
        {
            List<ModuleE> lst = null;
            try
            {
                lst = await _context.AspNetModules.ToListAsync();
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
            return lst;
        }

        public async Task<List<PermissionRoleAssigmentE>> GetRolesByPermissionList(string permissionId)
        {
            List<PermissionRoleAssigmentE> model = null;
            try
            {

                model = await _context.PermissionRoleAssigmentEs.FromSqlRaw("GetListRolesByPermission @PermissionId ",
                    new SqlParameter("PermissionId", permissionId)).ToListAsync();

            }
            catch (Exception ex)
            {

                throw new Exception(ex.Message);
            }
            return model;
        }

        public async Task<List<AspNetWithOutRolE>> GetRolesWithOutPermission(string permissionId)
        {
            List<AspNetWithOutRolE> model = null;
            try
            {
                model = await _context.AspNetWithOutRolEs.FromSqlRaw("GetRolesWithOutPermission @PermissionId ",
                    new SqlParameter("PermissionId", permissionId)).ToListAsync();
            }
            catch (Exception ex)
            {

                throw new Exception(ex.Message);
            }
            return model;
        }
    }
}
