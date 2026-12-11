using System.ComponentModel.DataAnnotations;

namespace TotalControl.Models
{
    public enum StudentStatus
    {
        ACTIVE,
        INACTIVE,
        EXPELLED
    }

    public class Students
    {
        [Key]
        public long Id { get; set; }
        public string ExternalStudentId { get; set; } = null!;
        public int RoomNumberId { get; set; }
        public long? UserId { get; set; }
        public string? Email { get; set; }
        public string FullName { get; set; } = null!;
        public string? GroupName { get; set; }
        public StudentStatus Status { get; set; }
        public DateTime? SyncedAt { get; set; }

        public Room Room { get; set; } = null!;
        public Users? User { get; set; }

        public ICollection<Accommodation> Accommodations { get; set; }
            = new List<Accommodation>();

        public ICollection<RoundRecords> RoundRecords { get; set; }
            = new List<RoundRecords>();

        public ICollection<Reprimand> Reprimands { get; set; }
            = new List<Reprimand>();

        public ICollection<Notification> Notifications { get; set; }
            = new List<Notification>();
    }
}