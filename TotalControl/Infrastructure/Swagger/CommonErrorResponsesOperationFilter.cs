using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using TotalControl.DTOs.Common;

namespace TotalControl.Infrastructure.Swagger
{
    /// <summary>
    /// Добавляет к операциям описание единого формата ошибки и признак необходимости
    /// Bearer-токена, если на действии или контроллере есть <see cref="AuthorizeAttribute"/>.
    /// </summary>
    public class CommonErrorResponsesOperationFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            var requiresAuth = context.MethodInfo.DeclaringType?.GetCustomAttributes(true).OfType<AuthorizeAttribute>().Any() == true
                               || context.MethodInfo.GetCustomAttributes(true).OfType<AuthorizeAttribute>().Any();

            var allowsAnonymous = context.MethodInfo.GetCustomAttributes(true).OfType<AllowAnonymousAttribute>().Any();

            operation.Responses ??= new OpenApiResponses();

            if (requiresAuth && !allowsAnonymous)
            {
                operation.Responses.TryAdd("401", ErrorResponse(context,
                    "Требуется авторизация: JWT-токен отсутствует, истёк или некорректен."));

                operation.Responses.TryAdd("403", ErrorResponse(context,
                    "Недостаточно прав для выполнения операции."));
            }
            else
            {
                operation.Responses.TryAdd("400", ErrorResponse(context, "Некорректные параметры запроса."));
            }

            operation.Responses.TryAdd("500", ErrorResponse(context, "Внутренняя ошибка сервера."));
        }

        private static OpenApiResponse ErrorResponse(OperationFilterContext context, string description) => new()
        {
            Description = description,
            Content = new Dictionary<string, OpenApiMediaType>
            {
                ["application/json"] = new()
                {
                    Schema = context.SchemaGenerator.GenerateSchema(
                        typeof(ErrorResponseDto),
                        context.SchemaRepository)
                }
            }.ToDictionary(kv => kv.Key, kv => (IOpenApiMediaType)kv.Value)
        };
    }
}
