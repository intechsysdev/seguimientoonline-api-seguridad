using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Models
{
    public class ApplicationE
    {
        [Key]
        public Guid IDApplication { get; set; }
        public string? NameApplication { get; set; }
        public string? UserApplicationAPI { get; set; }
        public string? PwdApplicationAPI { get; set; }

    }
}
