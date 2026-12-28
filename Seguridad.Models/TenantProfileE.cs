using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Models
{
    public class TenantProfileE
    {
        [Required]
        public int IDProfile { get; set; }
        [Required]
        public Guid IDTenant { get; set; }
    }
}
