using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Text;
using TotalControl.Context;
using TotalControl.DTOs.Common;
using TotalControl.Infrastructure.Clients;
using TotalControl.Infrastructure.Middleware;
using TotalControl.Infrastructure.Security;
using TotalControl.Infrastructure.Swagger;
using TotalControl.Services;

namespace TotalControl
{
    /// <summary>Точка входа приложения.</summary>
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            ConfigureServices(builder);

            var app = builder.Build();

            await InitializeDatabaseAsync(app);

            ConfigurePipeline(app);

            await app.RunAsync();
        }

        private static void ConfigureServices(WebApplicationBuilder builder)
        {
            var configuration = builder.Configuration;

            builder.Services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
            builder.Services.Configure<ExternalStudentApiOptions>(configuration.GetSection(ExternalStudentApiOptions.SectionName));
            builder.Services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));
            builder.Services.Configure<SeedOptions>(configuration.GetSection(SeedOptions.SectionName));

            var connectionString = configuration.GetConnectionString("Default")
                                   ?? throw new InvalidOperationException("Не задана строка подключения ConnectionStrings:Default.");

            builder.Services.AddDbContext<ApiContext>(options =>
            {
                options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 21)),
                    mysql => mysql.EnableRetryOnFailure(3));
            });

            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<ICurrentUserAccessor, CurrentUserAccessor>();
            builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();
            builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
            builder.Services.AddScoped<Infrastructure.Audit.IAuditLogger, Infrastructure.Audit.AuditLogger>();

            builder.Services.AddScoped<IAuthService, AuthService>();
            builder.Services.AddScoped<IStudentService, StudentService>();
            builder.Services.AddScoped<IRoomService, RoomService>();
            builder.Services.AddScoped<IAccommodationService, AccommodationService>();
            builder.Services.AddScoped<IRoundService, RoundService>();
            builder.Services.AddScoped<IReprimandService, ReprimandService>();
            builder.Services.AddScoped<IAbsenceRuleService, AbsenceRuleService>();
            builder.Services.AddScoped<INotificationService, NotificationService>();
            builder.Services.AddScoped<IEmailSender, EmailSender>();
            builder.Services.AddScoped<IAuditService, AuditService>();
            builder.Services.AddScoped<IStudentSyncService, StudentSyncService>();

            var apiOptions = configuration.GetSection(ExternalStudentApiOptions.SectionName)
                .Get<ExternalStudentApiOptions>() ?? new ExternalStudentApiOptions();

            builder.Services.AddSingleton<IExternalStudentTokenProvider, ExternalStudentTokenProvider>();

            builder.Services.AddHttpClient<IExternalStudentApiClient, ExternalStudentApiClient>(client =>
                {
                    client.Timeout = TimeSpan.FromSeconds(Math.Max(1, apiOptions.TimeoutSeconds));
                    client.DefaultRequestHeaders.Accept.Clear();
                })
                .SetHandlerLifetime(TimeSpan.FromMinutes(5));

            builder.Services.AddHttpClient(ExternalStudentTokenProvider.HttpClientName, client =>
                {
                    client.Timeout = TimeSpan.FromSeconds(Math.Max(1, apiOptions.TimeoutSeconds));
                })
                .SetHandlerLifetime(TimeSpan.FromMinutes(5));

            var jwtOptions = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();

            if (string.IsNullOrWhiteSpace(jwtOptions.SigningKey))
            {
                if (builder.Environment.IsDevelopment())
                {
                    // В режиме разработки ключ можно не задавать: генерируется на время запуска.
                    jwtOptions.SigningKey = Convert.ToBase64String(
                        System.Security.Cryptography.RandomNumberGenerator.GetBytes(48));
                }
                else
                {
                    throw new InvalidOperationException(
                        "Jwt:SigningKey не настроен. Задайте ключ в переменных окружения или секретах.");
                }
            }

            builder.Services.Configure<JwtOptions>(options =>
            {
                options.Issuer = jwtOptions.Issuer;
                options.Audience = jwtOptions.Audience;
                options.SigningKey = jwtOptions.SigningKey;
                options.AccessTokenMinutes = jwtOptions.AccessTokenMinutes;
                options.ClockSkewSeconds = jwtOptions.ClockSkewSeconds;
            });

            builder.Services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.IncludeErrorDetails = false;
                    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = jwtOptions.Issuer,
                        ValidateAudience = true,
                        ValidAudience = jwtOptions.Audience,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.FromSeconds(Math.Max(0, jwtOptions.ClockSkewSeconds)),
                        NameClaimType = System.Security.Claims.ClaimTypes.Name,
                        RoleClaimType = System.Security.Claims.ClaimTypes.Role
                    };

                    options.Events = new JwtBearerEvents
                    {
                        OnChallenge = async context =>
                        {
                            context.HandleResponse();
                            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                            context.Response.ContentType = "application/json";
                            await context.Response.WriteAsJsonAsync(new ErrorResponseDto
                            {
                                StatusCode = StatusCodes.Status401Unauthorized,
                                Error = "unauthorized",
                                Message = "Требуется авторизация: JWT-токен отсутствует или некорректен.",
                                TraceId = context.HttpContext.TraceIdentifier
                            });
                        },
                        OnForbidden = async context =>
                        {
                            context.Response.StatusCode = StatusCodes.Status403Forbidden;
                            context.Response.ContentType = "application/json";
                            await context.Response.WriteAsJsonAsync(new ErrorResponseDto
                            {
                                StatusCode = StatusCodes.Status403Forbidden,
                                Error = "forbidden",
                                Message = "Недостаточно прав для выполнения операции.",
                                TraceId = context.HttpContext.TraceIdentifier
                            });
                        }
                    };
                });

            builder.Services.AddAuthorization(options =>
            {
                options.DefaultPolicy = new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
                    .RequireAuthenticatedUser()
                    .Build();

                options.AddPolicy(AuthPolicies.Authenticated, policy => policy
                    .RequireAuthenticatedUser());

                options.AddPolicy(AuthPolicies.EmployeeOnly, policy => policy
                    .RequireAuthenticatedUser()
                    .RequireRole(AuthRoles.Employee));

                options.AddPolicy(AuthPolicies.StudentOrEmployee, policy => policy
                    .RequireAuthenticatedUser()
                    .RequireRole(AuthRoles.All));
            });

            builder.Services.AddControllers(options =>
                {
                    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
                })
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
                });

            builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(options =>
            {
                options.InvalidModelStateResponseFactory = context =>
                {
                    var errors = context.ModelState
                        .Where(kv => kv.Value is { Errors.Count: > 0 })
                        .ToDictionary(
                            kv => kv.Key,
                            kv => kv.Value!.Errors
                                .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage)
                                    ? "Некорректное значение."
                                    : e.ErrorMessage)
                                .ToArray());

                    return new BadRequestObjectResult(new ErrorResponseDto
                    {
                        StatusCode = StatusCodes.Status400BadRequest,
                        Error = "validation_error",
                        Message = "Параметры запроса некорректны.",
                        Errors = errors,
                        TraceId = context.HttpContext.TraceIdentifier
                    });
                };
            });

            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "TotalControl — REST API системы общежития",
                    Version = "v1",
                    Description =
                        "REST API учёта посещаемости, переселений и выговоров студентов общежития.\n\n" +
                        "**Авторизация.** Получите JWT в `POST /api/v1/auth/login` и передавайте его " +
                        "в заголовке `Authorization: Bearer <token>`.",
                    Contact = new OpenApiContact { Name = "TotalControl" }
                });

                options.AddBearerSecurity();
                options.AddXmlComments();
                options.AddCommonErrorResponses();
                options.UseInlineDefinitionsForEnums();
                options.CustomSchemaIds(ShortSchemaId);
                options.SchemaFilter<TotalControl.Infrastructure.Swagger.SwaggerExamplesSchemaFilter>();
                options.DocumentFilter<SwaggerDocumentFilters>();
                options.OperationFilter<QueryParameterExamplesFilter>();
                options.OperationFilter<SwaggerDocumentFilters>();
            });

            builder.Services.AddCors(options =>
            {
                options.AddPolicy(CorsPolicies.AllowConfigured, policy =>
                {
                    var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
                    if (origins.Length == 0)
                    {
                        policy.AllowAnyOrigin();
                    }
                    else
                    {
                        policy.WithOrigins(origins);
                    }

                    policy.AllowAnyHeader().AllowAnyMethod();
                });
            });

            builder.Services.AddProblemDetails();
        }

        /// <summary>
        /// Короткие имена схем: <c>PagedResponseDto&lt;StudentListItemDto&gt;</c> вместо
        /// полного имени типа с параметрами сборки.
        /// </summary>
        private static string ShortSchemaId(Type type)
        {
            if (type.IsGenericType)
            {
                var name = type.Name[..type.Name.IndexOf('`')];
                var args = string.Join("And", type.GetGenericArguments().Select(ShortSchemaId));
                return $"{name}Of{args}";
            }

            return type.Name;
        }

        private static void ConfigurePipeline(WebApplication app)
        {
            app.UseAppExceptionHandling();

            if (app.Environment.IsDevelopment() || app.Configuration.GetValue("Swagger:Enabled", true))
            {
                app.UseSwagger();
                app.UseSwaggerUI(options =>
                {
                    options.SwaggerEndpoint("/swagger/v1/swagger.json", "TotalControl API v1");
                    options.DocumentTitle = "TotalControl API";
                    options.DisplayRequestDuration();
                });
            }

            if (!app.Environment.IsDevelopment())
            {
                app.UseHsts();
                app.UseHttpsRedirection();
            }

            app.UseAuthentication();
            app.UseCors(CorsPolicies.AllowConfigured);
            app.UseAuthorization();

            app.MapControllers();
        }

        private static async Task InitializeDatabaseAsync(WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

            try
            {
                var context = scope.ServiceProvider.GetRequiredService<ApiContext>();
                await context.Database.MigrateAsync();

                var seeder = new DatabaseSeeder(
                    context,
                    scope.ServiceProvider.GetRequiredService<IPasswordHasher>(),
                    scope.ServiceProvider.GetRequiredService<
                        Microsoft.Extensions.Options.IOptions<SeedOptions>>(),
                    scope.ServiceProvider.GetRequiredService<ILogger<DatabaseSeeder>>());

                await seeder.SeedAsync();

                logger.LogInformation("База данных готова к работе.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Не удалось инициализировать базу данных.");
                throw;
            }
        }
    }
}
