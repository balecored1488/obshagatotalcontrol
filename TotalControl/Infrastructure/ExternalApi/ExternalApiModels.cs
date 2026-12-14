namespace TotalControl.Infrastructure.ExternalApi
{

    public class ExternalPagedResult<T>
    {
        public List<T>? Items { get; set; }
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
    }

    public class ExternalApplicationDto
    {
        public int Id { get; set; }
        public int ApplicantId { get; set; }
        public string? ApplicantFullName { get; set; }
        public string? ApplicantEmail { get; set; }
        public bool IsStudent { get; set; }
        public string? ProgramCode { get; set; }
        public string? ProgramName { get; set; }
        public int? GroupId { get; set; }
        public string? GroupName { get; set; }
        public string? Status { get; set; }
        public string? EnrollmentStatus { get; set; }
        public DateTime? CreatedAt { get; set; }
        public DateTime? SubmittedAt { get; set; }
    }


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
        public int PagesLoaded { get; set; }
        public List<string> Warnings { get; } = new();
    }
}
