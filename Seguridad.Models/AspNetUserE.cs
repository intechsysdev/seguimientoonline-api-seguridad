using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Models
{
    public class AspNetUserE
    {
        [Key]
        public string? Id { get; set; }
        public string? Email { get; set; }
        public bool EmailConfirmed { get; set; }
        public string? UserName { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? DNI { get; set; }
        public string? Phone { get; set; }
        public int PersonId { get; set; }
        public string? Tenant { get; set; }
        public string? Name { get; set; }
    }
}
