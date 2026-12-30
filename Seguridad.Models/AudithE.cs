using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Models
{
    public class AudithE
    {
        [Key]
        public int AudithId { get; set; }
        public string? UserName { get; set; }
        public string? Module { get; set; }
        public DateTime CreatedDate { get; set; }

    }

    public class FilterAudith
    {
        /// <summary>Nombres de usuario. Vacío ([]) los trae todos.</summary>
        public string?[] Usuarios { get; set; }
        public DateTime? FecIni { get; set; }
        public DateTime? FecFin { get; set; }
    }
}
