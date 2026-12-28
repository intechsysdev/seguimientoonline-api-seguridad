using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Models
{
    public class UserTenantE
    {
        [Key]
        public string? UserId { get; set; }
        [Key]
        public Guid IDTenant { get; set; }
        public bool DefaultTenant { get; set; }
    }
}
