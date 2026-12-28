using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Models
{
    public class ModuleE
    {
        [Key]
        public string? Id { get; set; }
        public string? Name { get; set; }
        public string? ParentId { get; set; }
        public int ModuleLevel { get; set; }
    }
}
