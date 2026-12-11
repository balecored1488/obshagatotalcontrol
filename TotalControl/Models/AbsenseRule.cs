using System.ComponentModel.DataAnnotations;

namespace TotalControl.Models
{
    public class AbsenceRule
    {
        [Key]
        public long Id { get; set; }

        public string Name { get; set; } = null!;

        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        public long CreatedBy { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime UpdatedAt { get; set; }

        public Users Creator { get; set; } = null!;

        public ICollection<Reprimand> Reprimands { get; set; }
            = new List<Reprimand>();
    }
}