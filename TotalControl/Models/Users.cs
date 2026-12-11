using System.ComponentModel.DataAnnotations;

namespace TotalControl.Models
{
    public enum UserRole
    {
        EMPLOYEE,
        STUDENT
    }

    public class Users
    {
        [Key]
        public long Id { get; set; }
        public UserRole RoleType { get; set; }
        public string Login { get; set; } = null!;
        public string PasswordHash { get; set; } = null!;
        public string? Phone { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }

        public Employee? Employee { get; set; }
        public Students? Student { get; set; }
    }
}