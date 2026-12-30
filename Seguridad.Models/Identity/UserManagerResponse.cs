using Seguridad.Models.Dto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Models.Identity
{
    public class UserManagerResponse
    {
        /// <summary>Al iniciar sesión, el token. En los demás casos, el resultado en palabras.</summary>
        public string? Message { get; set; }
        /// <summary>Si la operación se completó.</summary>
        public bool? IsSuccess { get; set; }
        /// <summary>Motivos, cuando no se completó.</summary>
        public IEnumerable<string>? Errors { get; set; }
        /// <summary>Cuándo vence el token.</summary>
        public Nullable<DateTime> ExpireDate { get; set; }
        public string? UserId { get; set; }
        public string ?UrlEmail { get; set; }
        /// <summary>Rol del usuario.</summary>
        public string ?Role { get; set; }
        /// <summary>Qué puede leer y modificar en cada módulo.</summary>
        public List<PermissionDto>? Permissions { get; set; }
        /// <summary>Módulos que puede abrir.</summary>
        public List<ModuleRoleDto>? Modules { get; set; }
    }
}
