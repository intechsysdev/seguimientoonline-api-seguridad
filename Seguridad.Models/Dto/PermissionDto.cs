using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Models.Dto
{
    public class PermissionDto
    {
        public string? PermissionId { get; set; }
        public string? PermissionModuleId { get; set; }
        public string? PermissionName { get; set; }
        public string? ModuleName { get; set; }
        public bool CanRead { get; set; }
        public bool CanWrite { get; set; }
    }
}
