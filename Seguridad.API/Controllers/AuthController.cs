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

        [HttpPost("Register")]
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

        [HttpPost("Login")]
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

        [HttpPost("ForgetPassword")]
        public async Task<IActionResult> ForgetPassword(string email)
        {
            if (string.IsNullOrEmpty(email))
                return NotFound();

            var result = await _userService.FortgetPasswordAsync(email);

            if (result.IsSuccess == true)
                return Ok(result);

            return BadRequest(result);
        }

        [HttpPost("ChangedPassword")]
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

        [HttpPost("ResetPassword")]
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

        [HttpGet("ConfirmEmail")]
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

        [HttpPost("CreateRole/{role}")]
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

        [HttpPost("EditRole/{oldRole}/{newRole}")]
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
