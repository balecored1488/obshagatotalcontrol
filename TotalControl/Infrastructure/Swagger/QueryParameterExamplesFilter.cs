using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace TotalControl.Infrastructure.Swagger
{
    /// <summary>
    /// Убирает примеры значений у query-параметров. Swagger UI подставляет такие примеры
    /// в форму Try it out как заполненное значение, и запрос уходит с фильтрами,
    /// которые пользователь не задавал.
    /// </summary>
    public class QueryParameterExamplesFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            if (operation.Parameters is null)
            {
                return;
            }

            foreach (var item in operation.Parameters)
            {
                if (item.In != ParameterLocation.Query)
                {
                    continue;
                }

                if (item is OpenApiParameter parameter)
                {
                    parameter.Example = null;
                    parameter.Examples?.Clear();
                    ClearSchemaExamples(parameter.Schema);
                }

                ClearSchemaExamples(item.Schema);
            }
        }

        private static void ClearSchemaExamples(IOpenApiSchema? schema)
        {
            if (schema is not OpenApiSchema concrete)
            {
                return;
            }

            concrete.Examples?.Clear();
#pragma warning disable CS0618 // Очищаем устаревшее свойство: из него Swagger UI тоже берёт подстановку.
            concrete.Example = null;
#pragma warning restore CS0618
        }
    }
}
