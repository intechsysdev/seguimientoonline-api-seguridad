using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Models
{
    public class UserProfileE
    {
        [Key]
        public int UserProfileId { get; set; }
        public string? UserId { get; set; }
        public int IDProfile { get; set; }
    }
}
