using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Seguridad.Database;
using Seguridad.Models;
using Seguridad.Models.Dto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Service.Queries
{
    public interface IUserQueries {
        Task<List<AspNetUserE>> GetList();
        Task<AspNetUserE> GetById(string id);
        Task<UserPhotoDto> GetPhotoByEmail(string email);
        Task<List<UserAssigmentDto>> GetUserAssignments(string userId, string cmpy);
        Task<List<PermissionDto>> GetPermissionsByRole(string role);
        IQueryable<IdentityRole> GetListRoles();
        Task<List<ModuleRoleDto>> GetModulesByRole(string role);
    }
    public class UserQueries : IUserQueries
    {
        private readonly ApplicationDbContext _context;
        private RoleManager<IdentityRole> _roleManager;
        public UserQueries(
            ApplicationDbContext context, RoleManager<IdentityRole> roleManager )
        {
            _context = context;
            _roleManager = roleManager;
        }
        public IQueryable<IdentityRole> GetListRoles()
        {

            return _roleManager.Roles;
        }
        public async Task<List<AspNetUserE>> GetList()
        {
            List<AspNetUserE> lstUsersTenant = null;
            try
            {

                lstUsersTenant = await _context.AspNetUserDtos.FromSqlRaw("ListarUsuarios").ToListAsync();

            }
            catch (Exception ex)
            {

                throw new Exception(ex.Message);
            }
            return lstUsersTenant;
        }

        public async Task<UserPhotoDto> GetPhotoByEmail(string email)
        {
            List<UserPhotoDto> lstUsersTenant = null;
            try
            {

                lstUsersTenant = await _context.AspNetUserPhotosDtos.FromSqlRaw("GetPhotoByUser @Email ",
                    new SqlParameter("Email", email)).ToListAsync();
            }
            catch (Exception ex)
            {

                throw new Exception(ex.Message);
            }
            return lstUsersTenant.FirstOrDefault();
        }

        public async Task<AspNetUserE> GetById(string id)
        {
            List<AspNetUserE> lstUsersTenant = null;
            try
            {

                lstUsersTenant = await _context.AspNetUserDtos.FromSqlRaw("ConsultarUsuario @Id ",
                    new SqlParameter("Id", id)).ToListAsync();

            }
            catch (Exception ex)
            {

                throw new Exception(ex.Message);
            }
            return lstUsersTenant.FirstOrDefault();
        }

        public async Task<List<UserAssigmentDto>> GetUserAssignments(string userId, string cmpy)
        {
            List<UserAssigmentDto> lstUsersTenant = null;
            try
            {

                lstUsersTenant = await _context.UserAssigmentDtos.FromSqlRaw("ListarUsuariosAsignados @UserId, @Cmpy ",
                    new SqlParameter("UserId", userId),
                    new SqlParameter("Cmpy", cmpy)
                    ).ToListAsync();

            }
            catch (Exception ex)
            {

                throw new Exception(ex.Message);
            }
            return lstUsersTenant;

        }

        public async Task<List<PermissionDto>> GetPermissionsByRole(string role)
        {
            List<PermissionDto> lstUsersTenant = null;
            try
            {

                lstUsersTenant = await _context.PermissionDtos.FromSqlRaw("GetListPermissionsByRole @RoleName ",
                    new SqlParameter("RoleName", role)
                    ).ToListAsync();
            }
            catch (Exception ex)
            {

                throw new Exception(ex.Message);
            }
            return lstUsersTenant;

        }

        public async Task<List<ModuleRoleDto>> GetModulesByRole(string role)
        {
            List<ModuleRoleDto> lstUsersTenant = null;
            try
            {

                lstUsersTenant = await _context.ModuleRoleDtos.FromSqlRaw("GetListModulesByRole @RoleName ",
                    new SqlParameter("RoleName", role)
                    ).ToListAsync();
            }
            catch (Exception ex)
            {

                throw new Exception(ex.Message);
            }
            return lstUsersTenant;

        }


    }
}
