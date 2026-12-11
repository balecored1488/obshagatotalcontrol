using Microsoft.EntityFrameworkCore;
using TotalControl.Models;

namespace TotalControl.Context
{
    public class ApiContext : DbContext
    {
        public DbSet<AbsenceRule> AbsenceRules { get; set; }
        public DbSet<Accommodation> Accommodations { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<Employee> Employees { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<Reprimand> Reprimands { get; set; }
        public DbSet<Room> Rooms { get; set; }
        public DbSet<Round> Rounds { get; set; }
        public DbSet<RoundRecords> RoundRecords { get; set; }
        public DbSet<Students> Students { get; set; }
        public DbSet<StudentSyncLog> StudentSyncLogs { get; set; }
        public DbSet<Users> Users { get; set; }

        public ApiContext()
        {
            Database.EnsureCreated();
            AbsenceRules.Load();
            Accommodations.Load();
            AuditLogs.Load();
            Employees.Load();
            Notifications.Load();
            Reprimands.Load();
            Rooms.Load();
            Rounds.Load();
            RoundRecords.Load();
            Students.Load();
            StudentSyncLogs.Load();
            Users.Load();
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseMySql("server=127.0.0.1;uid=root;pwd=;database=total_control_db", new MySqlServerVersion(new Version(8, 0, 11)));
        }
    }
}
