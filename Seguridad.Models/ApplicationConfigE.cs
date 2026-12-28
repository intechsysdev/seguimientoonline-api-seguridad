using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Models
{
    public class ApplicationConfigE
    {
        [Key]
        public Guid IDApplicationConfig { get; set; }
        public Guid IDApplication { get; set; }
        public string? NameApplicationConfig { get; set; }
        public string? UserApplicationsConfigApi { get; set; }
        public string? PwdApplicationsConfigAPI { get; set; }
        public string? APIKeyApplicationsConfig { get; set; }
        public string? UrlApi { get; set; }


    }
}
