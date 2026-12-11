using System.ComponentModel.DataAnnotations;
using System.Text;

namespace TotalControl.Models
{
    public enum AttendanceStatus
    {
        PRESENT,
        ABSENT,
        EXCUSED
    }

    public class RoundRecords
    {
        [Key]
        public long Id { get; set; }
        public long RoundId { get; set; }
        public long StudentId { get; set; }
        public AttendanceStatus Status { get; set; }
        public DateTime RecordedAt { get; set; }

        public Round Round { get; set; } = null!;
        public Students Student { get; set; } = null!;
    }
}