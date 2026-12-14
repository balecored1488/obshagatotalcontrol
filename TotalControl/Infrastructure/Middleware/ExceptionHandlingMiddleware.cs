using TotalControl.DTOs.Common;
using TotalControl.Infrastructure.Exceptions;

namespace TotalControl.Infrastructure.Middleware
{
    /// <summary>
    /// Единая точка обработки ошибок: преобразует исключения в <see cref="ErrorResponseDto"/>
    /// без раскрытия трассировки стека и внутренних деталей.
    /// </summary>
    public class ExceptionHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;

        public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                await WriteErrorAsync(context, ex);
            }
        }

        private async Task WriteErrorAsync(HttpContext context, Exception exception)
        {
            if (context.Response.HasStarted)
            {
                _logger.LogWarning("Ответ уже начат, ошибка не сериализована: {Type}", exception.GetType().Name);
                return;
            }

            var traceId = context.TraceIdentifier;
            ErrorResponseDto response;

            switch (exception)
            {
                case ValidationAppException validation:
                    response = new ErrorResponseDto
                    {
                        StatusCode = validation.StatusCode,
                        Error = validation.Error,
                        Message = validation.Message,
                        Errors = validation.Errors,
                        TraceId = traceId
                    };
                    break;

                case AppException app:
                    response = new ErrorResponseDto
                    {
                        StatusCode = app.StatusCode,
                        Error = app.Error,
                        Message = app.Message,
                        TraceId = traceId
                    };
                    break;

                case BadHttpRequestException badRequest:
                    response = new ErrorResponseDto
                    {
                        StatusCode = StatusCodes.Status400BadRequest,
                        Error = "bad_request",
                        Message = "Некорректный формат запроса.",
                        TraceId = traceId
                    };
                    _logger.LogWarning(badRequest, "Некорректный запрос {TraceId}", traceId);
                    break;

                default:
                    response = new ErrorResponseDto
                    {
                        StatusCode = StatusCodes.Status500InternalServerError,
                        Error = "internal_error",
                        Message = "Внутренняя ошибка сервера. Обратитесь к администратору.",
                        TraceId = traceId
                    };
                    _logger.LogError(exception, "Необработанная ошибка при обработке запроса {TraceId}", traceId);
                    break;
            }

            context.Response.Clear();
            context.Response.StatusCode = response.StatusCode;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(response);
        }
    }

    public static class ExceptionHandlingMiddlewareExtensions
    {
        public static IApplicationBuilder UseAppExceptionHandling(this IApplicationBuilder app) =>
            app.UseMiddleware<ExceptionHandlingMiddleware>();
    }
}
