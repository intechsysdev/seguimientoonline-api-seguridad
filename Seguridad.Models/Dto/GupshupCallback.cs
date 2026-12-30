using System.Text.Json.Nodes;

namespace Seguridad.Models.Dto
{
    /// <summary>Evento que envía Gupshup.</summary>
    // Callback que envía Gupshup. Se mantiene igual al modelo de Migracion.Api
    // porque este API sólo actúa de pasamanos: recibe el mensaje, resuelve el
    // tenant por el country_code y lo reenvía tal cual al API del tenant.
    public class GupshupCallback
    {
        public string? app { get; set; }
        public long timestamp { get; set; }
        public int? version { get; set; }
        public string? type { get; set; }
        public JsonObject? payload { get; set; }
    }
}
