using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Models.Settings
{
    public class Settings
    {
        public string? Key { get; set; }
        public string? Audince { get; set; }
        public string? Issuer { get; set; }
        public string? UrlApp { get; set; }
        public string? UrlResetPassword { get; set; }
    }
}
