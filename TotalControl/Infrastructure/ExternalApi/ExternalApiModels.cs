namespace TotalControl.Infrastructure.ExternalApi
{
    /// <summary>Учётные данные для получения JWT внешней системы (POST /api/Auth/token).</summary>
    public class ExternalAuthRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>Ответ внешней системы с JWT-токеном.</summary>
    public class ExternalAuthResponse
    {
        public string? Token { get; set; }
        public DateTime? ExpiresAt { get; set; }
    }

    /// <summary>Студент из справочника внешней системы (GET /api/Students).</summary>
    public class ExternalStudentDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string? FullName { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public bool IsStudent { get; set; }
        public bool LivesInDormitory { get; set; }
        public int? GroupId { get; set; }
        public string? GroupName { get; set; }
    }

    /// <summary>Студент, приведённый к полям локальной модели.</summary>
    public class ExternalStudentRecord
    {
        public string ExternalStudentId { get; set; } = null!;
        public string FullName { get; set; } = null!;
        public string? Email { get; set; }
        public string? GroupName { get; set; }
    }

    public class ExternalStudentsFetchResult
    {
        public List<ExternalStudentRecord> Students { get; } = new();
        public int ReceivedCount { get; set; }
        public int SkippedCount { get; set; }
        public List<string> Warnings { get; } = new();
    }
}