using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Seguridad.Models;
using Seguridad.Models.Dto;
using Seguridad.Models.Identity;
using Seguridad.Models.Settings;
using Seguridad.Service.Commands;
using Seguridad.Service.Identity;
using Seguridad.Service.Queries;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Seguridad.API.Controllers
{
    /// <summary>Inicio de sesión, registro, claves y roles de los usuarios del portal.</summary>
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private IUserService _userService;
        private IUserCommand _userCommand;
        private IUserTenantCommand _userTenant;
        private IUserQueries _userQueries;
        private Settings _settings;
        public AuthController(IUserService userService, IUserCommand userCommand, IUserTenantCommand userTenant,IUserQueries userQueries, IOptions<Settings> settings)
        {
            _userService = userService;
            _settings = settings.Value;
            _userCommand = userCommand;
            _userTenant = userTenant;
            _userQueries = userQueries;
        }

        /// <summary>Registrar un usuario</summary>
        /// <remarks>
        /// Crea la cuenta y, con ella, los datos de la persona, sus compañías y sus perfiles.
        ///
        /// - `Tenant`: identificadores de las compañías a las que tendrá acceso.
        /// - `Profiles`: números de los perfiles. Envíe `[]` si no lleva.
        /// - `Rol`: debe existir antes de registrar al usuario.
        ///
        /// La clave debe tener al menos 5 caracteres y coincidir con `ConfirmPassword`. Si no se pudo crear,
        /// responde 400 y explica el motivo en `Errors`.
        /// </remarks>
        [HttpPost("Register")]
        [ProducesResponseType(typeof(UserManagerResponse), 200)]
        [ProducesResponseType(typeof(UserManagerResponse), 400)]
        public async Task<IActionResult> RegisterAsync([FromBody] RegisterViewModelDto model)
        {
            if (ModelState.IsValid)
            {
                RegisterViewModel modelRegister = new RegisterViewModel
                {
                    Email = model.Email,
                    ConfirmPassword = model.ConfirmPassword,
                    Password = model.Password
                };

                var result = await _userService.RegisterUserAsync(modelRegister,model.Rol);

                if (result.IsSuccess == true) {

                    var resultId = _userService.FindByEmail(modelRegister.Email);

                    AspNetUserE modelUsuario = new AspNetUserE()
                    {
                        DNI = model.DNI,
                        Email = model.Email,
                        EmailConfirmed = model.EmailConfirmed,
                        FirstName = model.FirstName,
                        LastName = model.LastName,
                        Phone = model.Phone,
                        UserName = model.UserName,
                        Id = resultId.Result.UserId
                    };


                    for (int i = 0; i < model.Tenant.Length; i++)
                    {
                        UserTenantE userTenant = new UserTenantE()
                        {
                            UserId = modelUsuario.Id,
                            IDTenant = Guid.Parse(model.Tenant[i]),
                            DefaultTenant = true
                        };
                        _userTenant.Insert(userTenant);
                    }

                    for (int i = 0; i < model.Profiles.Length; i++)
                    {
                        UserProfileE userProfiles = new UserProfileE()
                        {
                            UserId = modelUsuario.Id,
                            IDProfile = model.Profiles[i]
                        };
                        _userTenant.InsertProfile(userProfiles);
                    }

                    _userCommand.Insert(modelUsuario);
                    return Ok(result);
                }
                

                return BadRequest(result);
            }
            return BadRequest("Propiedades no validas");

        }

        /// <summary>Iniciar sesión</summary>
        /// <remarks>
        /// Valida el correo y la clave y devuelve el token con el que se llaman los demás endpoints.
        ///
        /// - **`Message` trae el token.** Envíelo en cada llamada como `Authorization: Bearer TOKEN`.
        /// - `ExpireDate` dice cuándo vence: 30 días después de iniciar sesión.
        /// - `Role`, `Permissions` y `Modules` dicen qué puede ver y hacer el usuario.
        ///
        /// Si el correo o la clave están mal, responde 400 con `IsSuccess` en `false` y el motivo en `Message`.
        /// </remarks>
        [HttpPost("Login")]
        [ProducesResponseType(typeof(UserManagerResponse), 200)]
        [ProducesResponseType(typeof(UserManagerResponse), 400)]
        public async Task<IActionResult> LoginAsync([FromBody] LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                var result = await _userService.LoginUserAsync(model);
                
                if (result.IsSuccess == true)
                {
                    List<PermissionDto> permission = await _userQueries.GetPermissionsByRole(result.Role);
                    List<ModuleRoleDto> modules = await _userQueries.GetModulesByRole(result.Role);
                    result.Permissions = permission;
                    result.Modules = modules;
                    return Ok(result);
                }
                   

                return BadRequest(result);
            }

            return BadRequest("Algunas propiedades no son validad");
        }

        /// <summary>Solicitar el restablecimiento de la clave</summary>
        /// <remarks>
        /// Envía al correo indicado un enlace para crear una clave nueva. El enlace no viene en la respuesta. El
        /// cambio se completa con `Auth/ResetPassword`.
        ///
        /// Si el usuario no existe o el correo no se pudo enviar, responde 400 con el motivo en `Message`.
        /// </remarks>
        [HttpPost("ForgetPassword")]
        [ProducesResponseType(typeof(UserManagerResponse), 200)]
        [ProducesResponseType(typeof(UserManagerResponse), 400)]
        public async Task<IActionResult> ForgetPassword(string email)
        {
            if (string.IsNullOrEmpty(email))
                return NotFound();

            var result = await _userService.FortgetPasswordAsync(email);

            if (result.IsSuccess == true)
                return Ok(result);

            return BadRequest(result);
        }

        /// <summary>Cambiar la clave conociendo la actual</summary>
        /// <remarks>
        /// Reemplaza la clave del usuario si `CurrentPassword` es correcta. La nueva debe tener al menos 5
        /// caracteres. Si algo no coincide, responde 400 con el motivo en `Message`.
        /// </remarks>
        [HttpPost("ChangedPassword")]
        [ProducesResponseType(typeof(UserManagerResponse), 200)]
        [ProducesResponseType(typeof(UserManagerResponse), 400)]
        public async Task<IActionResult> ChangedPassword(ChangedPasswordViewModel model)
        {
            if (ModelState.IsValid)
            {
                var result = await _userService.ChangePasswordAsync(model.Email,model.CurrentPassword, model.NewPassword);

                if (result.IsSuccess == true)
                    return Ok(result);

                return BadRequest(result);
            }

            return BadRequest("Algunos parametros no son validos");
        }

        /// <summary>Definir una clave nueva con el código de restablecimiento</summary>
        /// <remarks>
        /// Completa el proceso que empieza en `Auth/ForgetPassword`. Necesita el correo, el `Token` del enlace
        /// y la clave nueva dos veces. El código deja de servir después de usarlo.
        /// </remarks>
        [HttpPost("ResetPassword")]
        [ProducesResponseType(typeof(UserManagerResponse), 200)]
        [ProducesResponseType(typeof(UserManagerResponse), 400)]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordViewModel model)
        {
            if (ModelState.IsValid)
            {
                var result = await _userService.ResetPasswordAsync(model);

                if (result.IsSuccess == true)
                    return Ok(result);

                return BadRequest(result);
            }

            return BadRequest("Algunos parametros no son validos");
        }

        /// <summary>Confirmar el correo de un usuario</summary>
        /// <remarks>
        /// Es el enlace que abre el usuario para confirmar su cuenta. No devuelve datos: redirige a la página
        /// de confirmación del portal o, si el enlace no es válido, a la de error.
        /// </remarks>
        [HttpGet("ConfirmEmail")]
        [ProducesResponseType(302)]
        public async Task<IActionResult> ConfirmEmail(string userId, string token) {
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token))
                return NotFound();

            var result = await _userService.ConfirmEmailAsync(userId, token);

            if (result.IsSuccess == true)
            {
                return Redirect($"{_settings.UrlResetPassword}ConfirmEmail");
            }
            else {
                return Redirect($"{_settings.UrlResetPassword}NotFound");
            }
        }

        /// <summary>Crear un rol</summary>
        /// <remarks>
        /// Crea un rol vacío. Después hay que darle módulos con `Permissions/ManageModuleRole` y permisos con
        /// `Permissions/InsertPermissionRole`. Responde 400 si ya existe uno con ese nombre.
        /// </remarks>
        [HttpPost("CreateRole/{role}")]
        [ProducesResponseType(typeof(bool), 200)]
        [ProducesResponseType(typeof(bool), 400)]
        public async Task<IActionResult> CreateRole(string role)
        {
            if (ModelState.IsValid)
            {
                var result = await _userService.CreateRoleAsync(role);

                if (result)
                    return Ok(result);

                return BadRequest(result);
            }

            return BadRequest("Algunos parametros no son validos");
        }

        /// <summary>Cambiar el nombre de un rol</summary>
        /// <remarks>
        /// El rol conserva sus usuarios, módulos y permisos. Responde 400 si el rol no existe.
        /// </remarks>
        [HttpPost("EditRole/{oldRole}/{newRole}")]
        [ProducesResponseType(typeof(bool), 200)]
        [ProducesResponseType(typeof(bool), 400)]
        public async Task<IActionResult> EditRole(string oldRole, string newRole)
        {
            if (ModelState.IsValid)
            {
                var result = await _userService.EditRoleAsync(oldRole, newRole);

                if (result)
                    return Ok(result);

                return BadRequest(result);
            }

            return BadRequest("Algunos parametros no son validos");
        }
    }
}
