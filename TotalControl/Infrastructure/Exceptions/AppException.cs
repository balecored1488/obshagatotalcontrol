namespace TotalControl.Infrastructure.Exceptions
{
    /// <summary>
    /// Базовое доменное исключение, преобразуемое middleware в корректный HTTP-ответ.
    /// </summary>
    public abstract class AppException : Exception
    {
        protected AppException(int statusCode, string error, string message) : base(message)
        {
            StatusCode = statusCode;
            Error = error;
        }

        public int StatusCode { get; }

        public string Error { get; }
    }

    public class ValidationAppException : AppException
    {
        public ValidationAppException(string message, IDictionary<string, string[]>? errors = null)
            : base(StatusCodes.Status400BadRequest, "validation_error", message)
        {
            Errors = errors;
        }

        public IDictionary<string, string[]>? Errors { get; }
    }

    public class UnauthorizedAppException : AppException
    {
        public UnauthorizedAppException(string message)
            : base(StatusCodes.Status401Unauthorized, "unauthorized", message)
        {
        }
    }

    public class ForbiddenAppException : AppException
    {
        public ForbiddenAppException(string message)
            : base(StatusCodes.Status403Forbidden, "forbidden", message)
        {
        }
    }

    public class NotFoundAppException : AppException
    {
        public NotFoundAppException(string message)
            : base(StatusCodes.Status404NotFound, "not_found", message)
        {
        }
    }

    public class ConflictAppException : AppException
    {
        public ConflictAppException(string message)
            : base(StatusCodes.Status409Conflict, "conflict", message)
        {
        }
    }

    /// <summary>
    /// Внешняя система недоступна или вернула некорректный ответ.
    /// </summary>
    public class ExternalServiceException : AppException
    {
        public ExternalServiceException(string message, int statusCode = StatusCodes.Status502BadGateway)
            : base(statusCode, statusCode == StatusCodes.Status503ServiceUnavailable ? "service_unavailable" : "bad_gateway", message)
        {
        }
    }
}
