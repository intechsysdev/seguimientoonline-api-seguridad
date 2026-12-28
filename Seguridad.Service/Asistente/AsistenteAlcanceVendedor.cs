using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using System.Text.Json;

namespace Seguridad.Service.Asistente
{
    /// <summary>El vendedor que usa el chat desde la app EVA, tal como lo conoce EVA.</summary>
    public sealed record VendedorAsistente(string Codigo, string Nombre, string Region, string Territorio);

    /// <summary>
    /// Marca del servicio que limita las consultas de <see cref="AsistenteAppConfig"/>
    /// a los datos del vendedor. El chat de la app se niega a responder con un
    /// servicio que no la tenga, para que nunca exponga datos de toda la compañía.
    /// </summary>
    public interface IAsistenteConAlcanceVendedor
    {
    }

    /// <summary>
    /// Reglas del chat de la app: el vendedor solo consulta sus propios datos.
    ///
    /// No se confía en el modelo para esto. El servidor:
    ///  - solo expone una lista cerrada de herramientas (cualquier herramienta nueva
    ///    del MCP queda bloqueada hasta que se agregue aquí);
    ///  - quita del esquema los parámetros que identifican al vendedor y los llena
    ///    él mismo con el código, la región y el territorio del vendedor;
    ///  - antes de abrir la ficha de un cliente, comprueba que esté entre sus clientes.
    /// Productos e inventario son generales.
    /// </summary>
    public static class AsistenteAlcanceVendedor
    {
        private const string Cartera = "eva_consultar_cartera";
        private const string Pagos = "eva_listar_pagos";
        private const string BuscarClientes = "eva_buscar_clientes";
        private const string FichaCliente = "eva_obtener_cliente";
        private const string Indicadores = "eva_tablero_indicadores";
        private const string PedidosCliente = "eva_ultimos_pedidos_cliente";
        private const string Pedido = "eva_obtener_pedido";
        private const string Productos = "eva_buscar_productos";
        private const string Inventario = "eva_consultar_inventario";
        private const string ResumenVisitas = "eva_resumen_visitas";
        private const string Visitas = "eva_listar_visitas";
        private const string Vendedores = "eva_listar_vendedores";

        /// <summary>Herramienta -> parámetros que fija el servidor.</summary>
        private static readonly Dictionary<string, string[]> Permitidas = new(StringComparer.Ordinal)
        {
            [Cartera] = ["codigo_vendedor"],
            [BuscarClientes] = ["codigo_vendedor"],
            [ResumenVisitas] = ["codigo_vendedor"],
            [Visitas] = ["codigos_vendedores"],
            [Pagos] = ["region", "territorio"],
            [Indicadores] = ["region", "territorio"],
            [PedidosCliente] = ["region", "territorio"],
            [Pedido] = ["region", "territorio"],
            [FichaCliente] = [],
            [Productos] = [],
            [Inventario] = [],
        };

        public static bool Permitida(string herramienta) => Permitidas.ContainsKey(herramienta);

        /// <summary>Parámetros que el modelo no ve ni envía: los pone el servidor.</summary>
        public static IReadOnlyCollection<string> Fijados(string herramienta) =>
            Permitidas.TryGetValue(herramienta, out string[]? fijados) ? fijados : Array.Empty<string>();

        /// <summary>Reemplaza (o agrega) en los argumentos los datos del vendedor.</summary>
        public static void Fijar(string herramienta, IDictionary<string, object?> argumentos, VendedorAsistente vendedor)
        {
            foreach (string parametro in Fijados(herramienta))
            {
                argumentos[parametro] = parametro switch
                {
                    "codigo_vendedor" => vendedor.Codigo,
                    "codigos_vendedores" => new[] { vendedor.Codigo },
                    "region" => vendedor.Region,
                    "territorio" => vendedor.Territorio,
                    _ => argumentos.TryGetValue(parametro, out object? actual) ? actual : null,
                };
            }
        }

        /// <summary>
        /// Busca al vendedor en EVA por su código exacto. Devuelve null si no existe
        /// (el código que mandó la app no es un usuario de esa compañía).
        /// </summary>
        public static async Task<VendedorAsistente?> ResolverAsync(
            McpClient mcp, string compania, string codigo, CancellationToken cancellationToken)
        {
            JsonElement? raiz = await ConsultarAsync(mcp, Vendedores, new Dictionary<string, object?>
            {
                ["cmpy"] = compania,
                ["buscar"] = codigo,
                ["limite"] = 100,
            }, cancellationToken);

            foreach (JsonElement fila in Elementos(raiz))
            {
                if (!Igual(Texto(fila, "rusu_codusu"), codigo)) continue;

                string region = Texto(fila, "rusu_reg");
                string territorio = Texto(fila, "rusu_teri");
                if (region.Length == 0 || territorio.Length == 0) return null;

                string nombre = Texto(fila, "rusu_nombre");
                return new VendedorAsistente(Texto(fila, "rusu_codusu"), nombre.Length > 0 ? nombre : codigo, region, territorio);
            }
            return null;
        }

        /// <summary>true si el cliente está entre los asignados al vendedor.</summary>
        public static async Task<bool> EsClienteDelVendedorAsync(
            McpClient mcp, string compania, VendedorAsistente vendedor, string codigoCliente, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(codigoCliente)) return false;

            JsonElement? raiz = await ConsultarAsync(mcp, BuscarClientes, new Dictionary<string, object?>
            {
                ["cmpy"] = compania,
                ["codigo_vendedor"] = vendedor.Codigo,
                ["buscar"] = codigoCliente.Trim(),
                ["limite"] = 100,
            }, cancellationToken);

            return Elementos(raiz).Any(fila => Igual(Texto(fila, "rctt_cust"), codigoCliente));
        }

        /// <summary>El código de cliente que pidió el modelo para la ficha.</summary>
        public static string CodigoClientePedido(IDictionary<string, object?> argumentos) =>
            argumentos.TryGetValue("codigo_cliente", out object? valor) ? ComoTexto(valor) : string.Empty;

        public static bool EsFichaDeCliente(string herramienta) => herramienta == FichaCliente;

        private static async Task<JsonElement?> ConsultarAsync(
            McpClient mcp, string herramienta, Dictionary<string, object?> argumentos, CancellationToken cancellationToken)
        {
            CallToolResult resultado = await mcp.CallToolAsync(herramienta, argumentos, cancellationToken: cancellationToken);
            if (resultado.IsError == true) return null;

            string texto = string.Join("\n", resultado.Content.OfType<TextContentBlock>().Select(b => b.Text));
            try
            {
                using JsonDocument documento = JsonDocument.Parse(texto);
                return documento.RootElement.Clone();
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>Filas de una respuesta paginada del MCP (campo "elementos").</summary>
        private static IEnumerable<JsonElement> Elementos(JsonElement? raiz)
        {
            if (raiz is not { ValueKind: JsonValueKind.Object } objeto ||
                !objeto.TryGetProperty("elementos", out JsonElement elementos) ||
                elementos.ValueKind != JsonValueKind.Array)
                return Array.Empty<JsonElement>();

            return elementos.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.Object);
        }

        private static string Texto(JsonElement fila, string campo) =>
            fila.TryGetProperty(campo, out JsonElement valor) ? ComoTexto(valor) : string.Empty;

        private static string ComoTexto(object? valor) => valor switch
        {
            null => string.Empty,
            JsonElement { ValueKind: JsonValueKind.String } e => (e.GetString() ?? string.Empty).Trim(),
            JsonElement { ValueKind: JsonValueKind.Number } e => e.GetRawText(),
            JsonElement => string.Empty,
            _ => (valor.ToString() ?? string.Empty).Trim(),
        };

        private static bool Igual(string a, string b) =>
            string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
