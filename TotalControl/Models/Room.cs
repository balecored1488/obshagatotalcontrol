using System.ComponentModel.DataAnnotations;

namespace TotalControl.Models
{
    public class Room
    {
        [Key]
        public int RoomNumberId { get; set; }

        public int Capacity { get; set; }

        public ICollection<Students> Students { get; set; }
            = new List<Students>();
    }
}
