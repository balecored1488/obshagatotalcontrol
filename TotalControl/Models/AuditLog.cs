using System.ComponentModel.DataAnnotations;

namespace TotalControl.Models
{
    public class AuditLog
    {
        [Key]
        public long Id { get; set; }
        public long? UserId { get; set; }
        public string Action { get; set; } = null!;

        public string EntityType { get; set; } = null!;

        public long? EntityId { get; set; }

        public string? Details { get; set; }

        public DateTime CreatedAt { get; set; }

        public Users? User { get; set; }
    }
}
