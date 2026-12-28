using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Models.Dto
{
    public class UserAssigmentDto
    {
        [Key]
        public int AssignmentId { get; set; }
        public string? rusu_cmpy { get; set; }
        public string? rusu_codusu { get; set; }
    }
}
