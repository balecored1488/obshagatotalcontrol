using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TotalControl.Context;
using TotalControl.Infrastructure.Security;
using TotalControl.Models;

namespace TotalControl
{
    /// <summary>
    /// Первичное заполнение справочных данных: комнаты, учётная запись сотрудника
    /// и демонстрационная учётная запись студента. Выполняется идемпотентно.
    /// </summary>
    public class DatabaseSeeder
    {
        private readonly ApiContext _context;
        private readonly IPasswordHasher _passwordHasher;
        private readonly SeedOptions _options;
        private readonly ILogger<DatabaseSeeder> _logger;

        public DatabaseSeeder(
            ApiContext context,
            IPasswordHasher passwordHasher,
            IOptions<SeedOptions> options,
            ILogger<DatabaseSeeder> logger)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _options = options.Value;
            _logger = logger;
        }

        public async Task SeedAsync(CancellationToken cancellationToken = default)
        {
            if (!_options.Enabled)
            {
                return;
            }

            await SeedRoomsAsync(cancellationToken);
            await SeedAdminAsync(cancellationToken);
            await SeedEmployeeAsync(cancellationToken);
            await SeedStudentAsync(cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);
        }

        private async Task SeedRoomsAsync(CancellationToken cancellationToken)
        {
            if (_options.Rooms.Count == 0)
            {
                return;
            }

            var existing = await _context.Rooms
                .Select(r => r.RoomNumberId)
                .ToListAsync(cancellationToken);

            var missing = _options.Rooms
                .Where(r => r.Capacity > 0 && !existing.Contains(r.RoomNumberId))
                .Select(r => new Room { RoomNumberId = r.RoomNumberId, Capacity = r.Capacity })
                .ToList();

            if (missing.Count == 0)
            {
                return;
            }

            _context.Rooms.AddRange(missing);
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Добавлено комнат: {Count}", missing.Count);
        }

        private async Task SeedAdminAsync(CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(_options.AdminLogin))
            {
                return;
            }

            var exists = await _context.Users
                .AnyAsync(u => u.Login == _options.AdminLogin, cancellationToken);

            if (exists)
            {
                return;
            }

            var user = new Users
            {
                Login = _options.AdminLogin,
                PasswordHash = _passwordHasher.Hash(_options.AdminPassword),
                // Отдельной роли администратора в модели UserRole нет, поэтому
                // главный администратор использует роль сотрудника.
                RoleType = UserRole.EMPLOYEE,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync(cancellationToken);

            _context.Employees.Add(new Employee
            {
                UserId = user.Id,
                FullName = _options.AdminFullName,
                IsActive = true
            });

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Создана учётная запись главного администратора {Login}", _options.AdminLogin);
        }

        private async Task SeedEmployeeAsync(CancellationToken cancellationToken)
        {
            var exists = await _context.Users
                .AnyAsync(u => u.Login == _options.EmployeeLogin, cancellationToken);

            if (exists)
            {
                return;
            }

            var user = new Users
            {
                Login = _options.EmployeeLogin,
                PasswordHash = _passwordHasher.Hash(_options.EmployeePassword),
                RoleType = UserRole.EMPLOYEE,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync(cancellationToken);

            _context.Employees.Add(new Employee
            {
                UserId = user.Id,
                FullName = _options.EmployeeFullName,
                IsActive = true
            });

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Создана учётная запись сотрудника {Login}", _options.EmployeeLogin);
        }

        private async Task SeedStudentAsync(CancellationToken cancellationToken)
        {
            var exists = await _context.Users
                .AnyAsync(u => u.Login == _options.StudentLogin, cancellationToken);

            if (exists)
            {
                return;
            }

            var user = new Users
            {
                Login = _options.StudentLogin,
                PasswordHash = _passwordHasher.Hash(_options.StudentPassword),
                RoleType = UserRole.STUDENT,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync(cancellationToken);

            var student = new Students
            {
                ExternalStudentId = $"seed-{user.Id}",
                FullName = "Студент Демонстрационный",
                Email = "student@totalcontrol.local",
                GroupName = "ИС-21",
                Status = StudentStatus.ACTIVE,
                UserId = user.Id,
                SyncedAt = DateTime.UtcNow
            };

            _context.Students.Add(student);
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Создана учётная запись студента {Login}", _options.StudentLogin);
        }
    }
}
