using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Seguridad.Models.Identity;
using Seguridad.Models.Settings;
using Seguridad.Service.Correo;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Service.Identity
{
    public interface IUserService
    {
        Task<UserManagerResponse> RegisterUserAsync(RegisterViewModel model, string rol);
        Task<UserManagerResponse> LoginUserAsync(LoginViewModel model);
        Task<UserManagerResponse> FortgetPasswordAsync(string email);
        Task<UserManagerResponse> ResetPasswordAsync(ResetPasswordViewModel model);
        Task<UserManagerResponse> ConfirmEmailAsync(string userId, string token);
        Task<UserManagerResponse> FindByEmail(string email);
        Task<UserManagerResponse> ChangePasswordAsync(string email, string oldpassword, string newpassword);
        Task<bool> CreateRoleAsync(string roleName);
        Task<bool> EditRoleAsync(string oldRoleName, string newRoleName);
    }
    public class UserService : IUserService
    {
        private UserManager<IdentityUser> _userManager;
        private RoleManager<IdentityRole> _roleManager;
        private Settings _settings;
        private readonly ICorreoHelper _correoHelper;
        public UserService(UserManager<IdentityUser> userManager, IOptions<Settings> settings, RoleManager<IdentityRole> roleManager, ICorreoHelper correoHelper)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _settings = settings.Value;
            _correoHelper = correoHelper;
        }

        public async Task<UserManagerResponse> RegisterUserAsync(RegisterViewModel model, string rol)
        {

            if (model == null)
                throw new NullReferenceException("Register model is null");


            if (model.Password != model.ConfirmPassword)
                return new UserManagerResponse
                {
                    Message = "Confirm password",
                    IsSuccess = false
                };

            var identityUser = new IdentityUser
            {
                Email = model.Email,
                UserName = model.Email
            };

            var result = await _userManager.CreateAsync(identityUser, model.Password);
            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(identityUser, rol);
                var confirmEmailToken = await _userManager.GenerateEmailConfirmationTokenAsync(identityUser);

                var encodeEmailToken = Encoding.UTF8.GetBytes(confirmEmailToken);
                var validEmailToken = WebEncoders.Base64UrlEncode(encodeEmailToken);

                string url = $"{_settings.UrlApp}api/auth/confirmemail?userid={identityUser.Id}&token={validEmailToken}";

                return new UserManagerResponse
                {
                    Message = "Usuario creado",
                    IsSuccess = true,
                    UrlEmail = url
                };
            }

            return new UserManagerResponse
            {
                Message = "Usuario no creado",
                IsSuccess = false,
                Errors = result.Errors.Select(e => e.Description)
            };

        }

        public async Task<UserManagerResponse> LoginUserAsync(LoginViewModel model)
        {
            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                return new UserManagerResponse
                {
                    Message = "Email no encontrado",
                    IsSuccess = false
                };
            }

            var result = await _userManager.CheckPasswordAsync(user, model.Password);

            if (!result)
                return new UserManagerResponse
                {
                    Message = "Contraseña incorrecta",
                    IsSuccess = false
                };

            IList<string> lstRoles = await _userManager.GetRolesAsync(user);

            var claims = new[] {
            new Claim("Email", model.Email),
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim("Roles",lstRoles.FirstOrDefault())
            };


            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key));

            var token = new JwtSecurityToken(
                issuer: _settings.Issuer,
                audience: _settings.Audince,
                claims: claims,
                expires: DateTime.Now.AddDays(30),
                signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
            );

            string tokenAsString = new JwtSecurityTokenHandler().WriteToken(token);

            return new UserManagerResponse
            {
                Message = tokenAsString,
                IsSuccess = true,
                ExpireDate = token.ValidTo,
                UserId = user.Id,
                Role = lstRoles.FirstOrDefault()
            };
        }

        public async Task<UserManagerResponse> FortgetPasswordAsync(string email)
        {
            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
                return new UserManagerResponse
                {
                    Message = "Usuario no encontrado",
                    IsSuccess = false,
                };

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var encodedToken = Encoding.UTF8.GetBytes(token);
            var validToken = WebEncoders.Base64UrlEncode(encodedToken);

            string url = $"{_settings.UrlResetPassword}ResetPassword?email={Uri.EscapeDataString(user.Email!)}&token={validToken}";

            // El enlace solo sale por correo. No devolverlo en la respuesta: este endpoint es
            // anónimo y con el enlace se puede cambiar la clave de la cuenta.
            bool enviado = await _correoHelper.EnviarRestablecerClave(user.Email!, url);

            return new UserManagerResponse
            {
                Message = enviado
                    ? "Se ha enviado un email para restablecer tu contraseña."
                    : "No se pudo enviar el email. Intenta de nuevo más tarde.",
                IsSuccess = enviado
            };
        }

        public async Task<UserManagerResponse> ResetPasswordAsync(ResetPasswordViewModel model)
        {
            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
                return new UserManagerResponse
                {
                    Message = "Usuario no encontrado",
                    IsSuccess = false,
                };

            if (model.NewPassword != model.ConfirmPassword)
                return new UserManagerResponse
                {
                    Message = "Las contraseñas no coinciden",
                    IsSuccess = false,
                };



            var decodedToken = WebEncoders.Base64UrlDecode(model.Token);
            var normalToken = Encoding.UTF8.GetString(decodedToken);
            var result = await _userManager.ResetPasswordAsync(user, normalToken, model.NewPassword);

            if (result.Succeeded)
                return new UserManagerResponse
                {
                    Message = "Contraseña actualizada correctamente",
                    IsSuccess = true,
                };

            return new UserManagerResponse
            {
                Message = "Upps! Ha ocurrido un error",
                IsSuccess = false,
                Errors = result.Errors.Select(e => e.Description)
            };
        }

        public async Task<UserManagerResponse> ConfirmEmailAsync(string userId, string token)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return new UserManagerResponse
                {
                    Message = "Usuario no encontrado",
                    IsSuccess = false
                };

            var decodeToken = WebEncoders.Base64UrlDecode(token);
            string normalToken = Encoding.UTF8.GetString(decodeToken);

            var result = await _userManager.ConfirmEmailAsync(user, normalToken);

            if (result.Succeeded)
                return new UserManagerResponse
                {
                    Message = "Email confirmado correctamente",
                    IsSuccess = true,
                };

            return new UserManagerResponse
            {
                Message = "Upps! Ha ocurrido un error",
                IsSuccess = false,
                Errors = result.Errors.Select(e => e.Description)
            };

        }

        public async Task<UserManagerResponse> FindByEmail(string email)
        {
            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
                return new UserManagerResponse
                {
                    Message = "Usuario no encontrado",
                    IsSuccess = false
                };

            return new UserManagerResponse
            {
                Message = user.Id,
                IsSuccess = true,
                UserId = user.Id
            };

        }

        public async Task<UserManagerResponse> ChangePasswordAsync(string email, string oldpassword, string newpassword)
        {
            try
            {

                var user = await _userManager.FindByEmailAsync(email);
                if (user != null)
                {
                    var result = await _userManager.ChangePasswordAsync(user, oldpassword, newpassword);

                    if (result.Succeeded)
                    {
                        return new UserManagerResponse
                        {
                            Message = "Change password success",
                            IsSuccess = true
                        };
                    }
                    else
                    {

                        return new UserManagerResponse
                        {
                            Message = "Incorrect current password",
                            IsSuccess = false
                        };
                    }


                }
                else
                {
                    return new UserManagerResponse
                    {
                        Message = "Not user found",
                        IsSuccess = false
                    };
                }
            }
            catch (Exception ex)
            {

                return new UserManagerResponse
                {
                    Message = ex.Message,
                    IsSuccess = false
                };
            }
        }
        public async Task<bool> CreateRoleAsync(string roleName)
        {
            bool result = true;
            bool roleExists = await _roleManager.RoleExistsAsync(roleName);
            if (roleExists)
                result = false;
            else
                await _roleManager.CreateAsync(new IdentityRole(roleName));

            return result;
        }

        public async Task<bool> EditRoleAsync(string oldRoleName, string newRoleName)
        {
            bool result = true;
            var role = await _roleManager.FindByNameAsync(oldRoleName);
            if (role != null)
            {
                // Modificar el nombre del rol
                role.Name = newRoleName;
                await _roleManager.UpdateAsync(role);
            }
            else
            {
                result = false;
            }

            return result;

        }
    }
}
