using System.Security.Claims;
using TotalControl.Models;

namespace TotalControl.Infrastructure.Security
{
    /// <summary>Именованные политики авторизации.</summary>
    public static class AuthPolicies
    {
        /// <summary>Только сотрудники общежития.</summary>
        public const string EmployeeOnly = "EmployeeOnly";

        /// <summary>Аутентифицированный пользователь любой роли.</summary>
        public const string Authenticated = "Authenticated";

        /// <summary>Студент, а также сотрудники (сотрудник видит данные всех студентов).</summary>
        public const string StudentOrEmployee = "StudentOrEmployee";
    }

    /// <summary>Именованные политики CORS.</summary>
    public static class CorsPolicies
    {
        /// <summary>Источники из <c>Cors:AllowedOrigins</c>; при пустом списке разрешены любые.</summary>
        public const string AllowConfigured = "AllowConfigured";
    }

    /// <summary>Настраиваемые роли JWT.</summary>
    public static class AuthRoles
    {
        public const string Employee = nameof(UserRole.EMPLOYEE);
        public const string Student = nameof(UserRole.STUDENT);

        public static readonly string[] All = { Employee, Student };
    }

    public static class ClaimTypesEx
    {
        public const string UserId = "uid";
        public const string Login = "login";
        public const string StudentId = "sid";
        public const string EmployeeId = "eid";
    }

    /// <summary>Сведения о текущем пользователе, извлечённые из Claims.</summary>
    public class CurrentUser
    {
        public CurrentUser(long userId, string login, string role, long? studentId, long? employeeId)
        {
            UserId = userId;
            Login = login;
            Role = role;
            StudentId = studentId;
            EmployeeId = employeeId;
        }

        public long UserId { get; }
        public string Login { get; }
        public string Role { get; }
        public long? StudentId { get; }
        public long? EmployeeId { get; }

        public bool IsEmployee => string.Equals(Role, AuthRoles.Employee, StringComparison.OrdinalIgnoreCase);
        public bool IsStudent => string.Equals(Role, AuthRoles.Student, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Доступ к текущему пользователю из <see cref="HttpContext"/>.</summary>
    public interface ICurrentUserAccessor
    {
        CurrentUser? User { get; }

        CurrentUser RequireUser();
    }

    public class CurrentUserAccessor : ICurrentUserAccessor
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUserAccessor(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public CurrentUser? User
        {
            get
            {
                var principal = _httpContextAccessor.HttpContext?.User;
                if (principal?.Identity?.IsAuthenticated != true)
                {
                    return null;
                }

                var idClaim = principal.FindFirst(ClaimTypesEx.UserId)?.Value
                              ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (!long.TryParse(idClaim, out var userId))
                {
                    return null;
                }

                var login = principal.FindFirst(ClaimTypesEx.Login)?.Value ?? string.Empty;
                var role = principal.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;

                return new CurrentUser(
                    userId,
                    login,
                    role,
                    ParseNullableLong(principal.FindFirst(ClaimTypesEx.StudentId)?.Value),
                    ParseNullableLong(principal.FindFirst(ClaimTypesEx.EmployeeId)?.Value));
            }
        }

        public CurrentUser RequireUser() =>
            User ?? throw new Exceptions.UnauthorizedAppException("Требуется авторизация.");

        private static long? ParseNullableLong(string? value) =>
            long.TryParse(value, out var parsed) ? parsed : null;
    }
}
