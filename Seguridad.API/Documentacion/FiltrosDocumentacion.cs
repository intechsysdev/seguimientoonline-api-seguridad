#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.OpenApi;
using System.Text.Json.Nodes;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Seguridad.API.Documentacion
{
    /// <summary>
    /// Completa cada endpoint con lo que se deduce del código: significado de los
    /// parámetros, si pide credenciales y qué puede responder. Así no hay que
    /// repetirlo a mano en cada acción.
    /// </summary>
    public class FiltroOperaciones : IOperationFilter
    {
        public void Apply(OpenApiOperation operacion, OperationFilterContext contexto)
        {
            var accion = contexto.ApiDescription.ActionDescriptor as ControllerActionDescriptor;

            DescribirParametros(operacion, accion?.ControllerName,
                conEjemplo: HttpMethods.IsGet(contexto.ApiDescription.HttpMethod ?? ""));

            // Mismo criterio que ASP.NET: [AllowAnonymous] gana sobre [Authorize].
            var metadatos = contexto.ApiDescription.ActionDescriptor.EndpointMetadata;
            bool pideCredenciales = metadatos.OfType<IAuthorizeData>().Any()
                                    && !metadatos.OfType<IAllowAnonymous>().Any();

            // La app EVA no tiene sesión del portal: usa las credenciales del API de su compañía.
            bool credencialesCompania = accion?.ControllerName == "AsistenteApp";
            if (credencialesCompania || pideCredenciales)
            {
                var esquema = credencialesCompania ? DocumentacionExtensions.EsquemaCompania : DocumentacionExtensions.EsquemaToken;
                operacion.Security ??= new List<OpenApiSecurityRequirement>();
                operacion.Security.Add(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference(esquema, contexto.Document)] = new List<string>()
                });
            }

            DescribirRespuestas(operacion, contexto.MethodInfo.ReturnType, pideCredenciales || credencialesCompania);
            if (credencialesCompania && operacion.Responses!.TryGetValue("401", out var rechazo))
                rechazo.Description = "Faltan las credenciales de la compañía o no son válidas.";

            var etiquetas = new JsonArray();
            if (EsSoloConsulta(accion)) etiquetas.Add(Etiqueta("Solo consulta", "#1a7f4b"));
            if (credencialesCompania) etiquetas.Add(Etiqueta("Credenciales de la compañía", "#6d4bc3"));
            else if (!pideCredenciales) etiquetas.Add(Etiqueta("Sin sesión", "#b45309"));
            if (etiquetas.Count == 0) return;
            operacion.Extensions ??= new Dictionary<string, IOpenApiExtension>();
            operacion.Extensions["x-badges"] = new JsonNodeExtension(etiquetas);
        }

        /// <summary>POST que solo recibe filtros o una pregunta: no cambian datos.</summary>
        private static bool EsSoloConsulta(ControllerActionDescriptor? accion) =>
            accion != null && (accion.ControllerName, accion.ActionName) is
                ("Audiths", "List") or ("MobiControl", "Dispositivos") or ("Asistente", "Chat") or ("AsistenteApp", "Chat");

        private static void DescribirParametros(OpenApiOperation operacion, string? controlador, bool conEjemplo)
        {
            foreach (var parametro in (operacion.Parameters ?? new List<IOpenApiParameter>()).OfType<OpenApiParameter>())
            {
                var entrada = GlosarioParametros.Buscar(controlador, parametro.Name);
                if (entrada == null) continue;

                if (string.IsNullOrWhiteSpace(parametro.Description)) parametro.Description = entrada.Descripcion;

                // Solo en las consultas: el ejemplo llena el formulario de prueba, y en
                // un borrado dejaría una llamada real a un clic de distancia.
                if (!conEjemplo || parametro.Example != null || entrada.Ejemplo == null) continue;
                parametro.Example = parametro.Schema?.Type switch
                {
                    JsonSchemaType.Integer when int.TryParse(entrada.Ejemplo, out var numero) => JsonValue.Create(numero),
                    JsonSchemaType.Boolean when bool.TryParse(entrada.Ejemplo, out var valor) => JsonValue.Create(valor),
                    _ => JsonValue.Create(entrada.Ejemplo)
                };
            }
        }

        private static void DescribirRespuestas(OpenApiOperation operacion, Type retorno, bool pideCredenciales)
        {
            operacion.Responses ??= new OpenApiResponses();
            var respuestas = operacion.Responses;

            // Los textos por defecto vienen en inglés ("OK", "Bad Request").
            Describir("200", DescribirExito(retorno));
            Describir("302", "Redirige a una página del portal.");
            Describir("400", "Falta un dato o no es válido. El cuerpo explica el motivo.");
            Describir("401", "No autorizado.");
            Describir("403", "Su rol no tiene acceso.");
            Describir("404", "No existe.");
            Describir("409", "Ya existe uno con ese nombre.");
            Describir("500", "Error interno.");

            if (pideCredenciales) Agregar("401", "Falta el token o ya venció.");
            Agregar("500", "Error interno.");

            void Describir(string codigo, string descripcion)
            {
                if (respuestas.TryGetValue(codigo, out var respuesta)) respuesta.Description = descripcion;
            }

            void Agregar(string codigo, string descripcion)
            {
                if (!respuestas.ContainsKey(codigo)) respuestas[codigo] = new OpenApiResponse();
                respuestas[codigo].Description = descripcion;
            }
        }

        private static string DescribirExito(Type tipo)
        {
            while (tipo.IsGenericType &&
                   (tipo.GetGenericTypeDefinition() == typeof(Task<>) ||
                    tipo.GetGenericTypeDefinition() == typeof(ActionResult<>)))
            {
                tipo = tipo.GetGenericArguments()[0];
            }

            if (tipo == typeof(int)) return "Cantidad de registros afectados.";
            if (tipo == typeof(bool)) return "`true` si se completó.";
            if (tipo.IsGenericType &&
                (tipo.GetGenericTypeDefinition() == typeof(List<>) || tipo.GetGenericTypeDefinition() == typeof(IQueryable<>)))
                return "Lista de resultados. Vacía (`[]`) si no hay datos.";
            return "La llamada se procesó.";
        }

        private static JsonObject Etiqueta(string nombre, string color) => new()
        {
            ["name"] = nombre,
            ["color"] = color
        };
    }

    /// <summary>
    /// Agrupa los módulos por tema y les pone un nombre legible. El nombre interno
    /// (el del controlador) no cambia, así que los enlaces siguen sirviendo.
    /// </summary>
    public class FiltroGrupos : IDocumentFilter
    {
        public void Apply(OpenApiDocument documento, DocumentFilterContext contexto)
        {
            var usados = documento.Paths.Values
                .SelectMany(ruta => ruta.Operations?.Values ?? Enumerable.Empty<OpenApiOperation>())
                .SelectMany(operacion => operacion.Tags ?? Enumerable.Empty<OpenApiTagReference>())
                .Select(etiqueta => etiqueta.Name ?? "")
                .ToHashSet();
            var descritos = (documento.Tags ?? Enumerable.Empty<OpenApiTag>())
                .GroupBy(etiqueta => etiqueta.Name ?? "")
                .ToDictionary(grupo => grupo.Key, grupo => grupo.First());

            var etiquetas = new HashSet<OpenApiTag>();
            var grupos = new JsonArray();

            void AgregarGrupo(string nombre, IEnumerable<CatalogoModulos.Modulo> modulos)
            {
                var nombres = new JsonArray();
                foreach (var modulo in modulos.Where(m => usados.Remove(m.Controlador)))
                {
                    var etiqueta = descritos.GetValueOrDefault(modulo.Controlador)
                                   ?? new OpenApiTag { Name = modulo.Controlador };
                    etiqueta.Extensions ??= new Dictionary<string, IOpenApiExtension>();
                    etiqueta.Extensions["x-displayName"] = new JsonNodeExtension(JsonValue.Create(modulo.Nombre));
                    etiquetas.Add(etiqueta);
                    nombres.Add((JsonNode)modulo.Controlador);
                }
                if (nombres.Count == 0) return;
                grupos.Add(new JsonObject { ["name"] = nombre, ["tags"] = nombres });
            }

            foreach (var (grupo, modulos) in CatalogoModulos.Grupos) AgregarGrupo(grupo, modulos);
            AgregarGrupo(CatalogoModulos.GrupoPorDefecto,
                usados.OrderBy(n => n).Select(n => new CatalogoModulos.Modulo(n, n)).ToList());

            documento.Tags = etiquetas;
            documento.Extensions ??= new Dictionary<string, IOpenApiExtension>();
            documento.Extensions["x-tagGroups"] = new JsonNodeExtension(grupos);
        }
    }
}
