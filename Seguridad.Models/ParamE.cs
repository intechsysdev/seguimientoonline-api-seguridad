using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Models
{
    public class ParamE
    {
        [Key]
        public int ParamId { get; set; }
        public string? ParamName { get; set; }
        public string? ParamDescription { get; set; }
        public string? ParamType { get; set; }
        public string? ParamValue { get; set; }
    }
}
