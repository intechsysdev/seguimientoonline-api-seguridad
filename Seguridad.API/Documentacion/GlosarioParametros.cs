#nullable enable
using System;
using System.Collections.Generic;

namespace Seguridad.API.Documentacion
{
    /// <summary>
    /// Qué significa cada parámetro de ruta o consulta. Para describir uno distinto
    /// en un controlador, use la clave "Controlador.parametro"; un comentario
    /// &lt;param&gt; en la acción tiene prioridad sobre este glosario.
    /// </summary>
    public static class GlosarioParametros
    {
        public record Entrada(string Descripcion, string? Ejemplo = null);

        private static readonly Dictionary<string, Entrada> Entradas = new(StringComparer.OrdinalIgnoreCase)
        {
            // Usuarios y roles
            ["userId"] = new("Identificador del usuario del portal. Sale de `Users/GetList`."),
            ["user"] = new("Identificador del usuario del portal. Sale de `Users/GetList`."),
            ["Users.id"] = new("Identificador del usuario del portal. Sale de `Users/GetList`."),
            ["email"] = new("Correo del usuario.", "ana@ejemplo.com"),
            ["token"] = new("Código que viene en el enlace enviado al usuario."),
            ["role"] = new("Nombre del rol. Sale de `Users/GetListRoles`."),
            ["Auth.role"] = new("Nombre del rol nuevo."),
            ["oldRole"] = new("Nombre actual del rol."),
            ["newRole"] = new("Nombre nuevo del rol."),
            ["permissionId"] = new("Identificador del permiso. Sale de `Permissions/GetList`."),
            ["Permissions.id"] = new("Identificador de la asignación. Sale de `Permissions/GetRolesByPermissionList`."),
            ["Profiles.id"] = new("Número del perfil. Sale de `Profiles/GetList`.", "1"),
            ["codUsu"] = new("Código del vendedor en EVA."),

            // Compañías y configuración
            ["cmpy"] = new("Código de la compañía: `RE` Recamier, `DD` Dermodis, `LA` Lansey, `KR` Keramer.", "RE"),
            ["company"] = new("Código de la compañía: `RE` Recamier, `DD` Dermodis, `LA` Lansey, `KR` Keramer.", "RE"),
            ["compania"] = new("Código de la compañía: `RE` Recamier, `DD` Dermodis, `LA` Lansey, `KR` Keramer.", "RE"),
            ["tenantId"] = new("Identificador de la compañía (`IDTenant`). Sale de `Tenants/GetList`."),
            ["tenant"] = new("Identificador de la compañía (`IDTenant`). Sale de `Tenants/GetList`."),
            ["idConfig"] = new("Número del parámetro. Sale de `SettingsCompany/GetByCompany`."),
            ["ApplicationConfig.id"] = new("Identificador del servicio. Sale de `ApplicationConfig/GetList`."),
            ["name"] = new("Nombre del servicio externo, tal como se registró."),
            ["isProd"] = new("`true` para producción, `false` para pruebas.", "false"),
            ["Params.id"] = new("Número del valor.", "2"),

            // Pagos
            ["transaccionNumero"] = new("Número de la transacción que asignó la pasarela o el banco."),
            ["inv"] = new("Número de la factura."),

            // MobiControl
            ["deviceId"] = new("Identificador del equipo. Sale de `MobiControl/Dispositivos`."),
            ["desde"] = new("Primer día, en formato `yyyy-MM-dd`.", "2026-12-29"),
            ["hasta"] = new("Último día, en formato `yyyy-MM-dd`.", "2026-12-29"),
        };

        public static Entrada? Buscar(string? controlador, string? parametro) =>
            Entradas.TryGetValue($"{controlador}.{parametro}", out var propia) ? propia
            : Entradas.TryGetValue(parametro ?? "", out var general) ? general
            : null;
    }
}
