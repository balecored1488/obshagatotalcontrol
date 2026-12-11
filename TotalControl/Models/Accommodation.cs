using System.ComponentModel.DataAnnotations;

namespace TotalControl.Models
{
    public class Accommodation
    {
        [Key]
        public long Id { get; set; }

        public long StudentId { get; set; }

        public int? RoomOutId { get; set; }

        public int RoomInId { get; set; }

        public DateTime CheckDate { get; set; }

        public long CreatedBy { get; set; }

        public Students Student { get; set; } = null!;

        public Room? RoomOut { get; set; }

        public Room RoomIn { get; set; } = null!;

        public Users Creator { get; set; } = null!;
    }
}