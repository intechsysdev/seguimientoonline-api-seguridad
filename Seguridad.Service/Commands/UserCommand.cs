using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Seguridad.Database;
using Seguridad.Models;
using Seguridad.Models.Dto;
using Seguridad.Models.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Service.Commands
{
    public interface IUserCommand
    {
        int Insert(AspNetUserE model);
        bool UpdatePhoto(UserPhotoDto model);
        bool Delete(string id);
        bool Update(UserViewModel item);

        bool DeleteAssignments(string cmpy, string codUsu,string userId);

        int InsertAssignments(List<UserAssignmentE> items);
    }
    public class UserCommand : IUserCommand
    {
        private readonly ApplicationDbContext _context;

        public UserCommand(
            ApplicationDbContext context)
        {
            _context = context;
        }



        public bool Delete(string id)
        {
            bool result = false;
            int transaction = 0;
            try
            {
                transaction = _context.Database.ExecuteSqlRaw("EXEC EliminarUsuario @Id",
                      new SqlParameter("Id", id));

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

        public bool DeleteAssignments(string cmpy, string codUsu,string userId)
        {
            bool result = false;
            int transaction = 0;
            try
            {
                transaction = _context.Database.ExecuteSqlRaw("EXEC EliminarUsuarioAsignado @cmpy, @codUsu,@userId",
                      new SqlParameter("cmpy", cmpy),
                      new SqlParameter("codUsu", codUsu),
                      new SqlParameter("userId", userId)
                      );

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

       

        public bool Update(UserViewModel item)
        {
            bool result = false;
            int transaction = 0;
            try
            {
                transaction = _context.Database.ExecuteSqlRaw("EXEC ActualizarUsuario @Id, @UserName, @Email,@EmailConfirmed,@FirstName,@LastName,@DNI,@Phone, @Name",
                      new SqlParameter("Id", item.Id),
                      new SqlParameter("UserName", item.UserName),
                      new SqlParameter("Email", item.Email),
                      new SqlParameter("EmailConfirmed", item.EmailConfirmed),
                      new SqlParameter("FirstName", item.FirstName),
                      new SqlParameter("LastName", item.LastName),
                      new SqlParameter("DNI", item.DNI),
                      new SqlParameter("Phone", item.Phone),
                      new SqlParameter("Name", item.Name)
                      );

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

        public int Insert(AspNetUserE item)
        {
            int transaction = 0;
            try
            {
                transaction = _context.Database.ExecuteSqlRaw("EXEC InsertUsuario @UserId,@FirstName,@LastName,@DNI,@Phone ",
                       new SqlParameter("UserId", item.Id),
                       new SqlParameter("FirstName", item.FirstName),
                       new SqlParameter("LastName", item.LastName),
                       new SqlParameter("DNI", item.DNI),
                       new SqlParameter("Phone", item.Phone)
                       );
            }
            catch (Exception ex)
            {
                transaction = -1;
                throw new Exception(ex.Message);
            }
            return transaction;
        }

        public int InsertAssignments(List<UserAssignmentE> items) {
            int transaction = 0;
            try
            {
               _context.UsersAssignments.AddRange(items);
                transaction = _context.SaveChanges();
            }
            catch (Exception ex)
            {
                transaction = -1;
                throw new Exception(ex.Message);
            }
            return transaction;

        }

        public bool UpdatePhoto(UserPhotoDto model)
        {
            bool result = false;
            int transaction = 0;
            try
            {
                transaction = _context.Database.ExecuteSqlRaw("EXEC UpdatePhotoByUser @Id, @Photo ",
                      new SqlParameter("Id", model.ID),
                      new SqlParameter("Photo", model.Photo)
                      );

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
    }
}
