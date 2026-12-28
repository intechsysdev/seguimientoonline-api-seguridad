using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Models.Identity
{
    public class RegisterViewModelDto
    {
        [Required]
        [StringLength(50)]
        [EmailAddress]
        public string? Email { get; set; }
        [Required]
        [StringLength(50, MinimumLength = 5)]
        public string? Password { get; set; }
        [Required]
        [StringLength(50, MinimumLength = 5)]
        public string? ConfirmPassword { get; set; }
        public string? Id { get; set; }
        public bool EmailConfirmed { get; set; }
        public string? UserName { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? DNI { get; set; }
        public string? Phone { get; set; }
        public int PersonId { get; set; }
        public string?[] Tenant { get; set; }
        public int[] Profiles { get; set; }
        public string? Rol { get; set; }
    }
}
