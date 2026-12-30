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
        /// <summary>Identificador interno. Lo asigna el API.</summary>
        [Key]
        public Guid IDTenant { get; set; }
        public string? NameTenant { get; set; }
        /// <summary>Código de la compañía, por ejemplo RE. Con _TEST al final es su ambiente de pruebas.</summary>
        public string? IDCompanyTenant { get; set; }
        public string? NameCompanyTenant { get; set; }
        /// <summary>Dirección del API de la compañía.</summary>
        public string? APIUrlTenant { get; set; }
        public string? UserAPITenant { get; set; }
        public string? PwdAPITenant { get; set; }
        public Guid IDApplication { get; set; }
        public string? TimeZone { get; set; }
        /// <summary>Indicativo del país. Con él se reconoce de qué compañía es un evento de WhatsApp.</summary>
        public string? CountryCode { get; set; }
    }
}
