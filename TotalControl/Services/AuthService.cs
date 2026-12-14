using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using TotalControl.Context;
using TotalControl.DTOs.Auth;
using TotalControl.Infrastructure.Audit;
using TotalControl.Infrastructure.Exceptions;
using TotalControl.Infrastructure.Security;
using TotalControl.Models;

namespace TotalControl.Services
{
    /// <summary>Сервис авторизации и сведений о текущем пользователе.</summary>
    public interface IAuthService
    {
        Task<LoginResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default);

        Task<LogoutResponseDto> LogoutAsync(CancellationToken cancellationToken = default);

        Task<CurrentUserDto> GetCurrentUserAsync(CancellationToken cancellationToken = default);
    }

    public class AuthService : IAuthService
    {
        private readonly ApiContext _context;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IJwtTokenService _tokenService;
        private readonly ICurrentUserAccessor _currentUser;
        private readonly IAuditLogger _audit;
        private readonly ILogger<AuthService> _logger;

        public AuthService(
            ApiContext context,
            IPasswordHasher passwordHasher,
            IJwtTokenService tokenService,
            ICurrentUserAccessor currentUser,
            IAuditLogger audit,
            ILogger<AuthService> logger)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _tokenService = tokenService;
            _currentUser = currentUser;
            _audit = audit;
            _logger = logger;
        }

        public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
        {
            var login = request.Login.Trim();

            var user = await _context.Users
                .Include(u => u.Employee)
                .Include(u => u.Student)
                .FirstOrDefaultAsync(u => u.Login == login, cancellationToken);

            if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
            {
                _logger.LogWarning("Неудачная попытка входа для логина {Login}", login);
                throw new UnauthorizedAppException("Неверный логин или пароль.");
            }

            if (!user.IsActive)
            {
                throw new ForbiddenAppException("Учётная запись деактивирована.");
            }

            var employeeId = user.Employee?.Id;
            var studentId = user.Student?.Id;

            if (user.RoleType == UserRole.EMPLOYEE && employeeId is null)
            {
                throw new ForbiddenAppException("Для учётной записи сотрудника не заполнен профиль сотрудника.");
            }

            var (token, expiresAt) = _tokenService.CreateAccessToken(user, studentId, employeeId);

            _context.AuditLogs.Add(new AuditLog
            {
                UserId = user.Id,
                Action = AuditActions.Login,
                EntityType = nameof(Users),
                EntityId = user.Id,
                Details = null,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync(cancellationToken);

            return new LoginResponseDto
            {
                AccessToken = token,
                ExpiresAt = expiresAt,
                User = new CurrentUserDto
                {
                    Id = user.Id,
                    Login = user.Login,
                    Role = user.RoleType.ToString(),
                    Phone = user.Phone,
                    IsActive = user.IsActive,
                    FullName = user.Employee?.FullName ?? user.Student?.FullName,
                    StudentId = studentId,
                    EmployeeId = employeeId
                }
            };
        }

        public async Task<LogoutResponseDto> LogoutAsync(CancellationToken cancellationToken = default)
        {
            var current = _currentUser.RequireUser();

            _context.AuditLogs.Add(new AuditLog
            {
                UserId = current.UserId,
                Action = AuditActions.Logout,
                EntityType = nameof(Users),
                EntityId = current.UserId,
                Details = null,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync(cancellationToken);

            return new LogoutResponseDto { LoggedOutAt = DateTime.UtcNow };
        }

        public async Task<CurrentUserDto> GetCurrentUserAsync(CancellationToken cancellationToken = default)
        {
            var current = _currentUser.RequireUser();

            var user = await _context.Users
                .AsNoTracking()
                .Include(u => u.Employee)
                .Include(u => u.Student)
                .FirstOrDefaultAsync(u => u.Id == current.UserId, cancellationToken)
                ?? throw new UnauthorizedAppException("Пользователь не найден.");

            return new CurrentUserDto
            {
                Id = user.Id,
                Login = user.Login,
                Role = user.RoleType.ToString(),
                Phone = user.Phone,
                IsActive = user.IsActive,
                FullName = user.Employee?.FullName ?? user.Student?.FullName,
                StudentId = user.Student?.Id,
                EmployeeId = user.Employee?.Id
            };
        }
    }
}
