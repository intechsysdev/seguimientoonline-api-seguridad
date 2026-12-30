using System.Collections.Generic;

namespace Seguridad.Models.Dto
{
    /// <summary>Una variable de la compañía tal como la ve el portal.</summary>
    public class SettingAdminDto
    {
        public int IdConfig { get; set; }
        public string ConfigName { get; set; } = "";

        /// <summary>Valor del parámetro. Llega vacío en los privados.</summary>
        // Nulo en las privadas: su valor nunca sale del servidor.
        public string? Value { get; set; }

        /// <summary>Si es privado: su valor se puede reemplazar, pero no consultar.</summary>
        // CLAUDE… / MCP…: solo se pueden reemplazar.
        public bool EsPrivada { get; set; }

        /// <summary>Si tiene un valor guardado (es lo único que se sabe de una privada).</summary>
        public bool TieneValor { get; set; }

        /// <summary>Si la app lo recibe. Un parámetro inactivo no llega a ninguna compañía.</summary>
        // Falso si la variable está desactivada en ApplicationsSettings. Ese
        // catálogo es común a todas las compañías, así que el portal solo lo
        // muestra: la app no recibe la variable mientras esté desactivada.
        public bool Activa { get; set; }
    }

    /// <summary>Servidor de producción o de pruebas de la compañía, sin la clave.</summary>
    // SERVIDOR no es una variable: GetListSettingsByCompany lo arma con la fila
    // de Tenants de la compañía (producción) o de {compañía}_TEST (pruebas). Se
    // muestra sin la clave; se cambia en la página de Compañías.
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

    /// <summary>Parámetro que se crea o se cambia. Con IdConfig se cambia; sin él, se crea por nombre.</summary>
    // Alta o cambio de una variable. Con IdConfig se cambia el
    // valor de una que la compañía ya tiene (el nombre no se cambia: el catálogo
    // es de todas las compañías); sin él se crea por nombre y, si el nombre no
    // existe en el catálogo, se agrega.
    public class GuardarSettingDto
    {
        public string? Compania { get; set; }
        public int? IdConfig { get; set; }
        public string? ConfigName { get; set; }
        public string? Value { get; set; }
    }
}
