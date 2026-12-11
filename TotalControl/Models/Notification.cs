using System.ComponentModel.DataAnnotations;

namespace TotalControl.Models
{
    public enum NotificationStatus
    {
        PENDING,
        SENT,
        FAILED
    }

    public class Notification
    {
        [Key]
        public long Id { get; set; }
        public long StudentId { get; set; }
        public string Title { get; set; } = null!;
        public string Message { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public NotificationStatus DeliveryStatus { get; set; }

        public Students Student { get; set; } = null!;
    }
}