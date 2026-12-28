using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Seguridad.API.Filters
{
    public class JsonNodeSchemaFilter : ISchemaFilter
    {
        public void Apply(IOpenApiSchema schema, SchemaFilterContext context)
        {
            if (typeof(JsonNode).IsAssignableFrom(context.Type) ||
                typeof(JsonElement) == context.Type)
            {
                if (schema is OpenApiSchema concrete)
                {
                    concrete.Type = JsonSchemaType.Object;
                    concrete.Properties?.Clear();
                    concrete.AdditionalPropertiesAllowed = true;
                }
            }
        }
    }
}