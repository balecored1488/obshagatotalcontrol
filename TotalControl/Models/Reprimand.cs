using System.ComponentModel.DataAnnotations;

namespace TotalControl.Models
{
    public enum ReprimandStatus
    {
        ACTIVE,
        CANCELLED
    }

    public class Reprimand
    {
        [Key]
        public long Id { get; set; }
        public long StudentId { get; set; }
        public long RuleId { get; set; }
        public DateTime IssuedAt { get; set; }
        public long IssuedBy { get; set; }
        public ReprimandStatus Status { get; set; }
        public long? CancelledBy { get; set; }
        public DateTime? CancelledAt { get; set; }

        public Students Student { get; set; } = null!;
        public AbsenceRule Rule { get; set; } = null!;
        public Users Issuer { get; set; } = null!;
        public Users? Canceller { get; set; }
    }
}