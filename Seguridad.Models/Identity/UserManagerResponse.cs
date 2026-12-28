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
        public string? Message { get; set; }
        public bool? IsSuccess { get; set; }
        public IEnumerable<string>? Errors { get; set; }
        public Nullable<DateTime> ExpireDate { get; set; }
        public string? UserId { get; set; }
        public string ?UrlEmail { get; set; }
        public string ?Role { get; set; }
        public List<PermissionDto>? Permissions { get; set; }
        public List<ModuleRoleDto>? Modules { get; set; }
    }
}
