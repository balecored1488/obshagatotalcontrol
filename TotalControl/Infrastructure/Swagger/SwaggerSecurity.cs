using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace TotalControl.Infrastructure.Swagger
{
    /// <summary>Регистрация схемы JWT Bearer в документе OpenAPI.</summary>
    public static class SwaggerSecurity
    {
        public const string SchemeName = "Bearer";

        public static void AddBearerSecurity(this SwaggerGenOptions options)
        {
            options.AddSecurityDefinition(SchemeName, new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Name = "Authorization",
                Description =
                    "JWT-токен, полученный в `POST /api/v1/auth/login`. " +
                    "Введите только сам токен — Swagger добавит префикс `Bearer`."
            });

            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(SchemeName, document)] = new List<string>()
            });
        }

        /// <summary>Подключает XML-комментарии сборки к описанию Swagger.</summary>
        public static void AddXmlComments(this SwaggerGenOptions options)
        {
            var xmlPath = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
            }
        }

        /// <summary>
        /// Описывает стандартный ответ об ошибке для всех операций,
        /// чтобы документация не ограничивалась списком атрибутов контроллера.
        /// </summary>
        public static void AddCommonErrorResponses(this SwaggerGenOptions options)
        {
            options.OperationFilter<CommonErrorResponsesOperationFilter>();
        }
    }
}
