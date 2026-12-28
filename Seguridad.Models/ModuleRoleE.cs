using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Models
{
    public class ModuleRoleE
    {
        public string? ModuleId { get; set; }
        public string? RoleId { get; set; }
    }

    public class ModuleRoleAccess
    {
        public string? ModuleId { get; set; }
        public string? RoleName { get; set; }
        public string? Type { get; set; }
    }
}
