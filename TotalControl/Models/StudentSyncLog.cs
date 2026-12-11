using System.ComponentModel.DataAnnotations;

namespace TotalControl.Models
{
    public enum SyncStatus
    {
        RUNNING,
        SUCCESS,
        FAILED,
        PARTIAL
    }

    public class StudentSyncLog
    {
        [Key]
        public long Id { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public int ImportedCount { get; set; }
        public int UpdatedCount { get; set; }
        public int ErrorCount { get; set; }
        public SyncStatus Status { get; set; }
        public string? Details { get; set; }
    }
}