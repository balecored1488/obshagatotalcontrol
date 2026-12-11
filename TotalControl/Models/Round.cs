using System.ComponentModel.DataAnnotations;

namespace TotalControl.Models
{
    public class Round
    {
        [Key]
        public long Id { get; set; }

        public long ConductedBy { get; set; }

        public DateTime StartedAt { get; set; }

        public DateTime? CompletedAt { get; set; }

        public Users ConductedByUser { get; set; } = null!;

        public ICollection<RoundRecords> Records { get; set; }
            = new List<RoundRecords>();
    }
}
