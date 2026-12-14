using Microsoft.EntityFrameworkCore;
using TotalControl.Models;

namespace TotalControl.Context
{
    public class ApiContext : DbContext
    {
        public ApiContext(DbContextOptions<ApiContext> options) : base(options)
        {
        }

        public DbSet<AbsenceRule> AbsenceRules { get; set; } = null!;
        public DbSet<Accommodation> Accommodations { get; set; } = null!;
        public DbSet<AuditLog> AuditLogs { get; set; } = null!;
        public DbSet<Employee> Employees { get; set; } = null!;
        public DbSet<Notification> Notifications { get; set; } = null!;
        public DbSet<Reprimand> Reprimands { get; set; } = null!;
        public DbSet<Room> Rooms { get; set; } = null!;
        public DbSet<Round> Rounds { get; set; } = null!;
        public DbSet<RoundRecords> RoundRecords { get; set; } = null!;
        public DbSet<Students> Students { get; set; } = null!;
        public DbSet<StudentSyncLog> StudentSyncLogs { get; set; } = null!;
        public DbSet<Users> Users { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Users>(entity =>
            {
                entity.ToTable("users");
                entity.HasKey(u => u.Id);
                entity.Property(u => u.Id).HasColumnName("id");
                entity.Property(u => u.RoleType).HasColumnName("role_type").HasConversion<string>().HasMaxLength(20);
                entity.Property(u => u.Login).HasColumnName("login").HasMaxLength(100).IsRequired();
                entity.Property(u => u.PasswordHash).HasColumnName("password_hash").HasMaxLength(255).IsRequired();
                entity.Property(u => u.Phone).HasColumnName("phone").HasMaxLength(20);
                entity.Property(u => u.IsActive).HasColumnName("is_active").HasDefaultValue(true);
                entity.Property(u => u.CreatedAt).HasColumnName("created_at");
                entity.HasIndex(u => u.Login).IsUnique().HasDatabaseName("login");
            });

            modelBuilder.Entity<Employee>(entity =>
            {
                entity.ToTable("employees");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).HasColumnName("id");
                entity.Property(e => e.UserId).HasColumnName("user_id");
                entity.Property(e => e.FullName).HasColumnName("full_name").HasMaxLength(255).IsRequired();
                entity.Property(e => e.IsActive).HasColumnName("is_active").HasDefaultValue(true);
                entity.HasIndex(e => e.UserId).IsUnique().HasDatabaseName("user_id");
                entity.HasOne(e => e.User)
                    .WithOne(u => u.Employee)
                    .HasForeignKey<Employee>(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("fk_employees_users");
            });

            modelBuilder.Entity<Room>(entity =>
            {
                entity.ToTable("rooms");
                entity.HasKey(r => r.RoomNumberId);
                entity.Property(r => r.RoomNumberId).HasColumnName("room_number_id").ValueGeneratedNever();
                entity.Property(r => r.Capacity).HasColumnName("capacity");
                entity.ToTable(t => t.HasCheckConstraint("chk_room_capacity", "`capacity` > 0"));
            });

            modelBuilder.Entity<Students>(entity =>
            {
                entity.ToTable("students");
                entity.HasKey(s => s.Id);
                entity.Property(s => s.Id).HasColumnName("id");
                entity.Property(s => s.ExternalStudentId).HasColumnName("external_student_id").HasMaxLength(100).IsRequired();
                entity.Property(s => s.UserId).HasColumnName("user_id");
                entity.Property(s => s.Email).HasColumnName("email").HasMaxLength(255);
                entity.Property(s => s.FullName).HasColumnName("full_name").HasMaxLength(255).IsRequired();
                entity.Property(s => s.GroupName).HasColumnName("group_name").HasMaxLength(50);
                entity.Property(s => s.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20).HasDefaultValue(StudentStatus.ACTIVE);
                entity.Property(s => s.SyncedAt).HasColumnName("synced_at");

                entity.HasIndex(s => s.ExternalStudentId).IsUnique().HasDatabaseName("external_student_id");
                entity.HasIndex(s => s.UserId).IsUnique().HasDatabaseName("user_id");
                entity.HasIndex(s => s.FullName).HasDatabaseName("idx_students_name");

                entity.HasOne(s => s.User)
                    .WithOne(u => u.Student)
                    .HasForeignKey<Students>(s => s.UserId)
                    .OnDelete(DeleteBehavior.SetNull)
                    .HasConstraintName("fk_students_users");
            });

            modelBuilder.Entity<Accommodation>(entity =>
            {
                entity.ToTable("accommodation");
                entity.HasKey(a => a.Id);
                entity.Property(a => a.Id).HasColumnName("id");
                entity.Property(a => a.StudentId).HasColumnName("student_id");
                entity.Property(a => a.RoomOutId).HasColumnName("room_out_id");
                entity.Property(a => a.RoomInId).HasColumnName("room_in_id");
                entity.Property(a => a.CheckDate).HasColumnName("check_date").HasColumnType("date");
                entity.Property(a => a.CreatedBy).HasColumnName("created_by");

                entity.HasIndex(a => a.StudentId).HasDatabaseName("idx_accommodation_student");

                entity.HasOne(a => a.Student)
                    .WithMany(s => s.Accommodations)
                    .HasForeignKey(a => a.StudentId)
                    .OnDelete(DeleteBehavior.Cascade)
                    .HasConstraintName("fk_accommodation_student");

                entity.HasOne(a => a.RoomOut)
                    .WithMany()
                    .HasForeignKey(a => a.RoomOutId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("fk_accommodation_room_out");

                entity.HasOne(a => a.RoomIn)
                    .WithMany()
                    .HasForeignKey(a => a.RoomInId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("fk_accommodation_room_in");

                entity.HasOne(a => a.Creator)
                    .WithMany()
                    .HasForeignKey(a => a.CreatedBy)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("fk_accommodation_creator");
            });

            modelBuilder.Entity<Round>(entity =>
            {
                entity.ToTable("rounds");
                entity.HasKey(r => r.Id);
                entity.Property(r => r.Id).HasColumnName("id");
                entity.Property(r => r.ConductedBy).HasColumnName("conducted_by");
                entity.Property(r => r.CompletedAt).HasColumnName("completed_at");

                entity.HasOne(r => r.ConductedByUser)
                    .WithMany()
                    .HasForeignKey(r => r.ConductedBy)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("fk_rounds_user");
            });

            modelBuilder.Entity<RoundRecords>(entity =>
            {
                entity.ToTable("round_records");
                entity.HasKey(r => r.Id);
                entity.Property(r => r.Id).HasColumnName("id");
                entity.Property(r => r.RoundId).HasColumnName("round_id");
                entity.Property(r => r.StudentId).HasColumnName("student_id");
                entity.Property(r => r.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
                entity.Property(r => r.RecordedAt).HasColumnName("recorded_at");

                entity.HasIndex(r => new { r.RoundId, r.StudentId }).IsUnique().HasDatabaseName("uq_round_student");
                entity.HasIndex(r => new { r.StudentId, r.Status }).HasDatabaseName("idx_records_student_status");

                entity.HasOne(r => r.Round)
                    .WithMany(x => x.Records)
                    .HasForeignKey(r => r.RoundId)
                    .OnDelete(DeleteBehavior.Cascade)
                    .HasConstraintName("fk_records_round");

                entity.HasOne(r => r.Student)
                    .WithMany(s => s.RoundRecords)
                    .HasForeignKey(r => r.StudentId)
                    .OnDelete(DeleteBehavior.Cascade)
                    .HasConstraintName("fk_records_student");
            });

            modelBuilder.Entity<AbsenceRule>(entity =>
            {
                entity.ToTable("absence_rules");
                entity.HasKey(r => r.Id);
                entity.Property(r => r.Id).HasColumnName("id");
                entity.Property(r => r.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
                entity.Property(r => r.Description).HasColumnName("description").HasColumnType("text");
                entity.Property(r => r.IsActive).HasColumnName("is_active").HasDefaultValue(true);
                entity.Property(r => r.CreatedBy).HasColumnName("created_by");
                entity.Property(r => r.CreatedAt).HasColumnName("created_at");
                entity.Property(r => r.UpdatedAt).HasColumnName("updated_at");

                entity.HasOne(r => r.Creator)
                    .WithMany()
                    .HasForeignKey(r => r.CreatedBy)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("fk_rules_creator");
            });

            modelBuilder.Entity<Reprimand>(entity =>
            {
                entity.ToTable("reprimands");
                entity.HasKey(r => r.Id);
                entity.Property(r => r.Id).HasColumnName("id");
                entity.Property(r => r.StudentId).HasColumnName("student_id");
                entity.Property(r => r.RuleId).HasColumnName("rule_id");
                entity.Property(r => r.IssuedAt).HasColumnName("issued_at");
                entity.Property(r => r.IssuedBy).HasColumnName("issued_by");
                entity.Property(r => r.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
                entity.Property(r => r.CancelledBy).HasColumnName("cancelled_by");
                entity.Property(r => r.CancelledAt).HasColumnName("cancelled_at");

                entity.HasIndex(r => r.StudentId).HasDatabaseName("idx_reprimands_student");

                entity.HasOne(r => r.Student)
                    .WithMany(s => s.Reprimands)
                    .HasForeignKey(r => r.StudentId)
                    .OnDelete(DeleteBehavior.Cascade)
                    .HasConstraintName("fk_reprimands_student");

                entity.HasOne(r => r.Rule)
                    .WithMany(x => x.Reprimands)
                    .HasForeignKey(r => r.RuleId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("fk_reprimands_rule");

                entity.HasOne(r => r.Issuer)
                    .WithMany()
                    .HasForeignKey(r => r.IssuedBy)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("fk_reprimands_issuer");

                entity.HasOne(r => r.Canceller)
                    .WithMany()
                    .HasForeignKey(r => r.CancelledBy)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("fk_reprimands_canceller");
            });

            modelBuilder.Entity<Notification>(entity =>
            {
                entity.ToTable("notifications");
                entity.HasKey(n => n.Id);
                entity.Property(n => n.Id).HasColumnName("id");
                entity.Property(n => n.StudentId).HasColumnName("student_id");
                entity.Property(n => n.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
                entity.Property(n => n.Message).HasColumnName("message").HasColumnType("text").IsRequired();
                entity.Property(n => n.CreatedAt).HasColumnName("created_at");
                entity.Property(n => n.DeliveryStatus).HasColumnName("delivery_status").HasConversion<string>().HasMaxLength(20);

                entity.HasIndex(n => n.StudentId).HasDatabaseName("idx_notifications_student");

                entity.HasOne(n => n.Student)
                    .WithMany(s => s.Notifications)
                    .HasForeignKey(n => n.StudentId)
                    .OnDelete(DeleteBehavior.Cascade)
                    .HasConstraintName("fk_notifications_student");
            });

            modelBuilder.Entity<AuditLog>(entity =>
            {
                entity.ToTable("audit_log");
                entity.HasKey(a => a.Id);
                entity.Property(a => a.Id).HasColumnName("id");
                entity.Property(a => a.UserId).HasColumnName("user_id");
                entity.Property(a => a.Action).HasColumnName("action").HasMaxLength(100).IsRequired();
                entity.Property(a => a.EntityType).HasColumnName("entity_type").HasMaxLength(100).IsRequired();
                entity.Property(a => a.EntityId).HasColumnName("entity_id");
                entity.Property(a => a.Details).HasColumnName("details").HasColumnType("json");
                entity.Property(a => a.CreatedAt).HasColumnName("created_at");

                entity.HasIndex(a => a.UserId).HasDatabaseName("idx_audit_user");
                entity.HasIndex(a => new { a.EntityType, a.EntityId }).HasDatabaseName("idx_audit_entity");

                entity.HasOne(a => a.User)
                    .WithMany()
                    .HasForeignKey(a => a.UserId)
                    .OnDelete(DeleteBehavior.SetNull)
                    .HasConstraintName("fk_audit_user");
            });

            modelBuilder.Entity<StudentSyncLog>(entity =>
            {
                entity.ToTable("student_sync_log");
                entity.HasKey(l => l.Id);
                entity.Property(l => l.Id).HasColumnName("id");
                entity.Property(l => l.StartedAt).HasColumnName("started_at");
                entity.Property(l => l.CompletedAt).HasColumnName("completed_at");
                entity.Property(l => l.ImportedCount).HasColumnName("imported_count");
                entity.Property(l => l.UpdatedCount).HasColumnName("updated_count");
                entity.Property(l => l.ErrorCount).HasColumnName("error_count");
                entity.Property(l => l.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
                entity.Property(l => l.Details).HasColumnName("details").HasColumnType("text");
            });
        }
    }
}
