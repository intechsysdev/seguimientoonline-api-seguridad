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
    public interface IUserTenantCommand
    {
        int Insert(UserTenantE item);
        bool Delete(UserTenantE item);
        int InsertProfile(UserProfileE item);
        bool AssignmentCompany(string tenantId, string userId);
        void DeleteTenant(string userId, string[] tenantId);
        void DeleteProfile(string userId);
    }
    public class UserTenantCommand : IUserTenantCommand
    {
        private readonly ApplicationDbContext _context;

        public UserTenantCommand(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public int Insert(UserTenantE item)
        {
            int result = 0;
            try
            {
              
                _context.UsersTenants.Add(item);
                result = _context.SaveChanges();
            }
            catch (Exception ex)
            {
                result = -1;
                throw new Exception(ex.Message);
            }
            return result;
        }

        public void DeleteTenant(string userId, string[] tenantId)
        {
            try
            {
                
                IEnumerable<Guid> lstActual = _context.UsersTenants.Where(x => x.UserId == userId).ToList().Select(x=>x.IDTenant);
                IEnumerable<Guid> convertTenant = tenantId.Select(Guid.Parse);
                IEnumerable<Guid> listaEliminar;
                IEnumerable<Guid> listaAdicionar;

                listaEliminar = lstActual.Except(convertTenant);
                listaAdicionar = convertTenant.Except(lstActual);
                if (listaEliminar.Count() > 0)
                {
                    foreach (var item in listaEliminar)
                    {
                        UserTenantE itemTenant = _context.UsersTenants.Where(x => x.UserId == userId && x.IDTenant == item).FirstOrDefault();
                        _context.UsersTenants.Remove(itemTenant);
                        _context.SaveChanges();
                    }
                }

                if(listaAdicionar.Count() > 0)
                {
                    List<UserTenantE> lstNew = new List<UserTenantE>();
                    foreach (var item in listaAdicionar)
                    {
                        UserTenantE itemTenant = new UserTenantE()
                        {
                            DefaultTenant = false,
                            IDTenant = item,
                            UserId = userId
                        };
                        lstNew.Add(itemTenant);
                    }
                    _context.UsersTenants.AddRange(lstNew);
                    _context.SaveChanges();
                }

                List<UserTenantE> lstTotal = _context.UsersTenants.Where(x => x.UserId == userId).ToList();

                if (!lstTotal.Any(x => x.DefaultTenant))
                {
                    lstTotal.First().DefaultTenant = true;
                    _context.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public void DeleteProfile(string userId)
        {
            
            try
            {

                List<UserProfileE> lstActual = _context.UsersProfiles.Where(x => x.UserId == userId).ToList();

                if (lstActual.Count > 0)
                {
                    _context.UsersProfiles.RemoveRange(lstActual);
                    _context.SaveChanges();
                }

            }
            catch (Exception ex)
            {
                
                throw new Exception(ex.Message);
            }

        }

        public bool AssignmentCompany(string tenantId, string userId)
        {
            bool result = false;
            try
            {
                int transaction = _context.Database.ExecuteSqlRaw("EXEC AssignmentCompany @UserId, @IdTenant",
                      new SqlParameter("UserId", userId),
                      new SqlParameter("IdTenant", tenantId));

                if (transaction != 0)
                {
                    result = true;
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
        public int InsertProfile(UserProfileE item)
        {
            int result = 0;
            try
            {
                _context.UsersProfiles.Add(item);
                result = _context.SaveChanges();
            }
            catch (Exception ex)
            {
                result = -1;
                throw new Exception(ex.Message);
            }
            return result;
        }

        public bool Delete(UserTenantE item)
        {
            bool result = false;
            try
            {
                _context.UsersTenants.Remove(item);
                _context.SaveChanges();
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
