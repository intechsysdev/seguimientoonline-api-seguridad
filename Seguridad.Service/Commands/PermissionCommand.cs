using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Seguridad.Database;
using Seguridad.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Service.Commands
{
    public interface IPermissionCommand
    {
        int Insert(PermissionE item);
        int InsertPermissionModule(PermissionModuleE item);
        int InsertPermissionRole(PermissionRoleE item);
        int DeletePermissionRole(string id);
        bool ManageModuleRole(ModuleRoleAccess item);
    }
    public class PermissionCommand : IPermissionCommand
    {
        private readonly ApplicationDbContext _context;

        public PermissionCommand(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public int Insert(PermissionE item)
        {
            int result = 0;
            try
            {
                item.Id = Guid.NewGuid().ToString();
                _context.AspNetPermissions.Add(item);
                result = _context.SaveChanges();
            }
            catch (Exception ex)
            {
                result = -1;
                throw new Exception(ex.Message);
            }
            return result;
        }

        public int InsertPermissionModule(PermissionModuleE item)
        {
            int result = 0;
            try
            {
                item.Id = Guid.NewGuid().ToString();
                _context.AspNetPermissionsModules.Add(item);
                result = _context.SaveChanges();
            }
            catch (Exception ex)
            {
                result = -1;
                throw new Exception(ex.Message);
            }
            return result;
        }
        public int InsertPermissionRole(PermissionRoleE item)
        {
            int result = 0;
            try
            {
                item.Id = Guid.NewGuid().ToString();
                _context.AspNetPermissionsRoles.Add(item);
                result = _context.SaveChanges();
            }
            catch (Exception ex)
            {
                result = -1;
                throw new Exception(ex.Message);
            }
            return result;
        }

        public bool ManageModuleRole(ModuleRoleAccess item)
        {
            bool result = false;
            int transaction = 0;
            try
            {
                transaction = _context.Database.ExecuteSqlRaw("EXEC GestionarAccesoModulosRol @RoleName, @ModuleId, @Type",
                      new SqlParameter("RoleName", item.RoleName.ToLower()),
                      new SqlParameter("ModuleId", item.ModuleId),
                      new SqlParameter("Type", item.Type));

                if (transaction != 0)
                {
                    result = true;
                }
            }
            catch (Exception ex)
            {
                result = false;
                throw new Exception(ex.Message);
            }
            return result;
        }

        public int DeletePermissionRole(string id)
        {
            int result = 0;
            try
            {
                PermissionRoleE item = _context.AspNetPermissionsRoles.Find(id);
                if(item != null)
                {
                    _context.AspNetPermissionsRoles.Remove(item);
                    result = _context.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                result = -1;
                throw new Exception(ex.Message);
            }
            return result;
        }
    }
}
