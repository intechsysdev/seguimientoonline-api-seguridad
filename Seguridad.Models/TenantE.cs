using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Models
{
    public class TenantE
    {
        [Key]
        public Guid IDTenant { get; set; }
        public string? NameTenant { get; set; }
        public string? IDCompanyTenant { get; set; }
        public string? NameCompanyTenant { get; set; }
        public string? APIUrlTenant { get; set; }
        public string? UserAPITenant { get; set; }
        public string? PwdAPITenant { get; set; }
        public Guid IDApplication { get; set; }
        public string? TimeZone { get; set; }
        public string? CountryCode { get; set; }
    }
}
