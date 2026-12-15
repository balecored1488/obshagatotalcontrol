namespace TotalControl.Infrastructure.Security
{
    /// <summary>Настройки JWT-аутентификации.</summary>
    public class JwtOptions
    {
        public const string SectionName = "Jwt";

        public string Issuer { get; set; } = "TotalControl";
        public string Audience { get; set; } = "TotalControlClients";
        public string SigningKey { get; set; } = string.Empty;
        public int AccessTokenMinutes { get; set; } = 480;
        public int ClockSkewSeconds { get; set; } = 30;
    }

    /// <summary>Настройки внешнего API студентов.</summary>
    public class ExternalStudentApiOptions
    {
        public const string SectionName = "ExternalStudentApi";

        public string BaseUrl { get; set; } = string.Empty;

        /// <summary>Путь получения JWT: POST с email и паролем.</summary>
        public string AuthPath { get; set; } = "api/Auth/token";

        /// <summary>Путь справочника зачисленных студентов.</summary>
        public string StudentsPath { get; set; } = "api/Students";

        /// <summary>Учётная запись интеграции во внешней системе.</summary>
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

        /// <summary>Заданный вручную токен: используется, если учётные данные не указаны.</summary>
        public string BearerToken { get; set; } = string.Empty;

        public int TimeoutSeconds { get; set; } = 30;

        /// <summary>Токен обновляется за это время до истечения срока.</summary>
        public int TokenRefreshSecondsBeforeExpiry { get; set; } = 120;

        public bool IsConfigured => !string.IsNullOrWhiteSpace(BaseUrl);

        public bool HasCredentials =>
            !string.IsNullOrWhiteSpace(Email) && !string.IsNullOrWhiteSpace(Password);
    }

    /// <summary>Настройки отправки уведомлений.</summary>
    public class EmailOptions
    {
        public const string SectionName = "Email";

        /// <summary>Режим доставки: File (в каталог MailDropDirectory) или Smtp.</summary>
        public string Mode { get; set; } = "File";
        public string From { get; set; } = "no-reply@totalcontrol.local";
        public string MailDropDirectory { get; set; } = "MailDrop";
        public SmtpOptions Smtp { get; set; } = new();
    }

    public class SmtpOptions
    {
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 587;
        public bool UseSsl { get; set; } = true;
        public string User { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>Настройки первичного заполнения справочных данных.</summary>
    public class SeedOptions
    {
        public const string SectionName = "Seed";

        public bool Enabled { get; set; } = true;
        public string AdminLogin { get; set; } = "Admin";
        public string AdminPassword { get; set; } = "Admin";
        public string AdminFullName { get; set; } = "Главный администратор";
        public string EmployeeLogin { get; set; } = "employee";
        public string EmployeePassword { get; set; } = "Employee#2026";
        public string EmployeeFullName { get; set; } = "Администратор общежития";
        public string StudentLogin { get; set; } = "student";
        public string StudentPassword { get; set; } = "Student#2026";
        public List<SeedRoom> Rooms { get; set; } = new();
    }

    public class SeedRoom
    {
        public int RoomNumberId { get; set; }
        public int Capacity { get; set; }
    }
}
