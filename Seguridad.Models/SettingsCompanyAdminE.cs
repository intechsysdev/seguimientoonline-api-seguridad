using System.Collections.Generic;

namespace Seguridad.Models.Dto
{
    /// <summary>Una variable de la compañía tal como la ve el portal.</summary>
    public class SettingAdminDto
    {
        public int IdConfig { get; set; }
        public string ConfigName { get; set; } = "";

        /// <summary>Nulo en las privadas: su valor nunca sale del servidor.</summary>
        public string? Value { get; set; }

        /// <summary>CLAUDE… / MCP…: solo se pueden reemplazar.</summary>
        public bool EsPrivada { get; set; }

        /// <summary>Si tiene un valor guardado (es lo único que se sabe de una privada).</summary>
        public bool TieneValor { get; set; }

        /// <summary>
        /// Falso si la variable está desactivada en ApplicationsSettings. Ese
        /// catálogo es común a todas las compañías, así que el portal solo lo
        /// muestra: la app no recibe la variable mientras esté desactivada.
        /// </summary>
        public bool Activa { get; set; }
    }

    /// <summary>
    /// SERVIDOR no es una variable: GetListSettingsByCompany lo arma con la fila
    /// de Tenants de la compañía (producción) o de {compañía}_TEST (pruebas). Se
    /// muestra sin la clave; se cambia en la página de Compañías.
    /// </summary>
    public class ServidorCompaniaDto
    {
        public string Ambiente { get; set; } = "";
        public string IDCompanyTenant { get; set; } = "";
        public string? Url { get; set; }
        public string? Usuario { get; set; }
    }

    public class SettingsCompaniaDto
    {
        public string Compania { get; set; } = "";
        public List<SettingAdminDto> Variables { get; set; } = new();
        public List<ServidorCompaniaDto> Servidores { get; set; } = new();
    }

    /// <summary>Una variable del catálogo, para sugerir nombres al crear.</summary>
    public class SettingCatalogoDto
    {
        public int IdConfig { get; set; }
        public string ConfigName { get; set; } = "";
        public bool Activa { get; set; }
    }

    /// <summary>
    /// Alta o cambio de una variable. Con <see cref="IdConfig"/> se cambia el
    /// valor de una que la compañía ya tiene (el nombre no se cambia: el catálogo
    /// es de todas las compañías); sin él se crea por nombre y, si el nombre no
    /// existe en el catálogo, se agrega.
    /// </summary>
    public class GuardarSettingDto
    {
        public string? Compania { get; set; }
        public int? IdConfig { get; set; }
        public string? ConfigName { get; set; }
        public string? Value { get; set; }
    }
}
