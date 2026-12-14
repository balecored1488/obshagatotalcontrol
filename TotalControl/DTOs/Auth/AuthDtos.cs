using System.ComponentModel.DataAnnotations;

namespace TotalControl.DTOs.Auth
{
    /// <summary>Запрос на авторизацию.</summary>
    public class LoginRequestDto
    {
        /// <summary>Логин пользователя.</summary>
        /// <example>employee</example>
        [Required(ErrorMessage = "Логин обязателен.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Логин должен содержать от 3 до 100 символов.")]
        public string Login { get; set; } = null!;

        /// <summary>Пароль пользователя.</summary>
        /// <example>Admin</example>
        [Required(ErrorMessage = "Пароль обязателен.")]
        [StringLength(128, ErrorMessage = "Пароль не должен превышать 128 символов.")]
        public string Password { get; set; } = null!;
    }

    /// <summary>Ответ с JWT-токеном.</summary>
    public class LoginResponseDto
    {
        /// <summary>JWT access-токен.</summary>
        public string AccessToken { get; set; } = null!;

        /// <summary>Тип токена.</summary>
        /// <example>Bearer</example>
        public string TokenType { get; set; } = "Bearer";

        /// <summary>Момент истечения токена в UTC.</summary>
        public DateTime ExpiresAt { get; set; }

        /// <summary>Сведения о пользователе.</summary>
        public CurrentUserDto User { get; set; } = null!;
    }

    /// <summary>Сведения о текущем пользователе.</summary>
    public class CurrentUserDto
    {
        /// <summary>Идентификатор пользователя.</summary>
        /// <example>1</example>
        public long Id { get; set; }

        /// <summary>Логин.</summary>
        /// <example>employee</example>
        public string Login { get; set; } = null!;

        /// <summary>Роль: EMPLOYEE или STUDENT.</summary>
        /// <example>EMPLOYEE</example>
        public string Role { get; set; } = null!;

        /// <summary>Телефон.</summary>
        public string? Phone { get; set; }

        /// <summary>Признак активности учётной записи.</summary>
        public bool IsActive { get; set; }

        /// <summary>ФИО сотрудника или студента.</summary>
        /// <example>Администратор общежития</example>
        public string? FullName { get; set; }

        /// <summary>Идентификатор связанного студента (для роли STUDENT).</summary>
        public long? StudentId { get; set; }

        /// <summary>Идентификатор связанного сотрудника (для роли EMPLOYEE).</summary>
        public long? EmployeeId { get; set; }
    }

    /// <summary>Результат выхода из системы.</summary>
    public class LogoutResponseDto
    {
        /// <summary>Сообщение о результате.</summary>
        /// <example>Сессия завершена.</example>
        public string Message { get; set; } = "Сессия завершена.";

        /// <summary>Момент завершения сессии в UTC.</summary>
        public DateTime LoggedOutAt { get; set; }
    }
}
