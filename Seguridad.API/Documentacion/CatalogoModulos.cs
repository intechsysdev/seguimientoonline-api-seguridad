using System.Collections.Generic;

namespace Seguridad.API.Documentacion
{
    /// <summary>
    /// Orden, tema y nombre visible de cada controlador en la documentación. Un
    /// controlador que no esté aquí no se pierde: sale al final, en "Otros".
    /// </summary>
    public static class CatalogoModulos
    {
        public const string GrupoPorDefecto = "Otros";

        public record Modulo(string Controlador, string Nombre);

        public static readonly IReadOnlyList<(string Grupo, Modulo[] Modulos)> Grupos = new[]
        {
            ("Acceso y usuarios", new Modulo[]
            {
                new("Auth", "Inicio de sesión y claves"),
                new("Users", "Usuarios"),
                new("Permissions", "Permisos y módulos"),
                new("Profiles", "Perfiles"),
            }),
            ("Compañías y configuración", new Modulo[]
            {
                new("Tenants", "Compañías"),
                new("SettingsCompany", "Parámetros de la app"),
                new("ApplicationConfig", "Servicios externos"),
                new("Params", "Valores del portal"),
                new("Audiths", "Auditoría"),
            }),
            ("Pagos y mensajes", new Modulo[]
            {
                new("CashRecp", "Pagos"),
                new("WhatsApp", "WhatsApp"),
            }),
            ("Asistente", new Modulo[]
            {
                new("Asistente", "Chat del portal"),
                new("AsistenteApp", "Chat de la app EVA"),
            }),
            ("Equipos de los vendedores", new Modulo[]
            {
                new("MobiControl", "Ubicación y estado"),
            }),
        };
    }
}
