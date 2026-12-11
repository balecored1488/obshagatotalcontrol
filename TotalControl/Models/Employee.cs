using System.ComponentModel.DataAnnotations;

namespace TotalControl.Models
{
    public class Employee
    {
        [Key]
        public long Id { get; set; }

        public long UserId { get; set; }

        public string FullName { get; set; } = null!;

        public bool IsActive { get; set; } = true;

        public Users User { get; set; } = null!;
    }
}