using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Models
{
    public class ProfileE
    {
        [Key]
        public int IDProfile { get; set; }
        public string? NameProfile { get; set; }
        public Nullable<int> ParentProfileId { get; set; }
        public string? PathProfile { get; set; }
    }
}
