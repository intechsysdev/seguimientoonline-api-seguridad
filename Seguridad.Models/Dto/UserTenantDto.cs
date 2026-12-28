using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Models.Dto
{
    public class UserTenantDto
    {
        [Key]
        public Guid Id { get; set; }
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public string? UserName { get; set; }
        public string? NameTenant { get; set; }
        public string? NameCompanyTenant { get; set; }
    }
}
