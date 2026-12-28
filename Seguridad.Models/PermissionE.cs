using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Models
{
    public class PermissionE
    {
        [Key]
        public string? Id { get; set; }
        public string? Name { get; set; }
        public bool Active { get; set; }
    }

    public class PermissionModuleE
    {
        [Key]
        public string? Id { get; set; }
        public string? PermissionId { get; set; }
        public string?  ModuleId { get; set; }
        public bool CanRead { get; set; }
        public bool CanWrite { get; set; }
    }

    public class PermissionRoleE
    {
        [Key]
        public string? Id { get; set; }
        public string? RoleId { get; set; }
        public string? PermissionId { get; set; }
    }

    public class PermissionRoleAssigmentE
    {
        [Key]
        public string? Id { get; set; }
        public string? RoleName { get; set; }
        public string? PermissionName { get; set; }
        public bool Active { get; set; }
    }
}
