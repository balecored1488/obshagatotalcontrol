using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace TotalControl.Infrastructure.Swagger
{
    /// <summary>
    /// Приводит документ OpenAPI к компактному виду: адрес сервера, единственный
    /// content-type <c>application/json</c> и конверт страницы вместо отдельной схемы на каждый тип.
    /// </summary>
    public class SwaggerDocumentFilters : IDocumentFilter, IOperationFilter
    {
        /// <summary>
        /// Swagger UI отправляет запросы на тот же origin, с которого отдан документ.
        /// Без явного <c>servers</c> браузер строит абсолютный адрес от расположения страницы.
        /// </summary>
        public void Apply(OpenApiDocument document, DocumentFilterContext context)
        {
            document.Servers = new List<OpenApiServer>
            {
                new() { Url = "/", Description = "Текущий сервер" }
            };

            if (document.Components?.Schemas is not { } schemas)
            {
                return;
            }

            var pageWrappers = schemas
                .Where(kv => kv.Key.StartsWith("PagedResponseDtoOf", StringComparison.Ordinal)
                             && kv.Value is OpenApiSchema)
                .ToDictionary(kv => kv.Key, kv => (OpenApiSchema)kv.Value);

            if (pageWrappers.Count == 0)
            {
                return;
            }

            foreach (var operation in (document.Paths?.Values ?? Enumerable.Empty<IOpenApiPathItem>())
                         .SelectMany(path => path.Operations?.Values ?? Enumerable.Empty<OpenApiOperation>()))
            {
                if (operation.Responses is null)
                {
                    continue;
                }

                foreach (var response in operation.Responses.Values.OfType<OpenApiResponse>())
                {
                    Inline(response.Content, pageWrappers);
                }
            }

            foreach (var name in pageWrappers.Keys)
            {
                schemas.Remove(name);
            }
        }

        /// <summary>ASP.NET Core описывает тело как json, text/json и application/*+json.</summary>
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            KeepOnlyJson(operation.RequestBody?.Content);

            if (operation.Responses is null)
            {
                return;
            }

            foreach (var response in operation.Responses.Values.OfType<OpenApiResponse>())
            {
                KeepOnlyJson(response.Content);
            }
        }

        private static void Inline(
            IDictionary<string, IOpenApiMediaType>? content,
            IReadOnlyDictionary<string, OpenApiSchema> wrappers)
        {
            if (content is null)
            {
                return;
            }

            foreach (var mediaType in content.Values.OfType<OpenApiMediaType>())
            {
                if (mediaType.Schema is OpenApiSchemaReference reference
                    && reference.Reference?.Id is { } id
                    && wrappers.TryGetValue(id, out var wrapper))
                {
                    mediaType.Schema = wrapper;
                }
            }
        }

        private static void KeepOnlyJson(IDictionary<string, IOpenApiMediaType>? content)
        {
            if (content is null || content.Count <= 1)
            {
                return;
            }

            var json = content.FirstOrDefault(kv =>
                kv.Key.Equals("application/json", StringComparison.OrdinalIgnoreCase));

            if (json.Key is null)
            {
                return;
            }

            content.Clear();
            content[json.Key] = json.Value;
        }
    }
}
