using Microsoft.EntityFrameworkCore;
using TotalControl.Context;
using TotalControl.DTOs.Common;
using TotalControl.DTOs.Reprimands;
using TotalControl.Infrastructure.Audit;
using TotalControl.Infrastructure.Exceptions;
using TotalControl.Infrastructure.Security;
using TotalControl.Models;

namespace TotalControl.Services
{
    /// <summary>Сервис выдачи и отмены выговоров.</summary>
    public interface IReprimandService
    {
        Task<PagedResponseDto<ReprimandDto>> GetAsync(ReprimandQueryDto query, CancellationToken cancellationToken = default);

        Task<ReprimandDto> GetByIdAsync(long id, CancellationToken cancellationToken = default);

        Task<ReprimandDto> CreateAsync(CreateReprimandRequestDto request, CancellationToken cancellationToken = default);

        Task<ReprimandDto> CancelAsync(long id, CancellationToken cancellationToken = default);
    }

    public class ReprimandService : IReprimandService
    {
        private readonly ApiContext _context;
        private readonly ICurrentUserAccessor _currentUser;
        private readonly IAuditLogger _audit;
        private readonly ILogger<ReprimandService> _logger;

        public ReprimandService(
            ApiContext context,
            ICurrentUserAccessor currentUser,
            IAuditLogger audit,
            ILogger<ReprimandService> logger)
        {
            _context = context;
            _currentUser = currentUser;
            _audit = audit;
            _logger = logger;
        }

        public async Task<PagedResponseDto<ReprimandDto>> GetAsync(ReprimandQueryDto query, CancellationToken cancellationToken = default)
        {
            var source = _context.Reprimands.AsNoTracking();

            if (query.StudentId.HasValue)
            {
                source = source.Where(r => r.StudentId == query.StudentId.Value);
            }

            if (query.RuleId.HasValue)
            {
                source = source.Where(r => r.RuleId == query.RuleId.Value);
            }

            if (!string.IsNullOrWhiteSpace(query.Status))
            {
                var status = ParseStatus(query.Status);
                source = source.Where(r => r.Status == status);
            }

            if (query.From.HasValue)
            {
                var from = query.From.Value.ToUniversalTime();
                source = source.Where(r => r.IssuedAt >= from);
            }

            if (query.To.HasValue)
            {
                var to = query.To.Value.ToUniversalTime();
                source = source.Where(r => r.IssuedAt <= to);
            }

            var totalCount = await source.CountAsync(cancellationToken);

            var items = await source
                .OrderByDescending(r => r.IssuedAt)
                .ThenByDescending(r => r.Id)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .Select(r => new ReprimandDto
                {
                    Id = r.Id,
                    StudentId = r.StudentId,
                    StudentFullName = r.Student.FullName,
                    RuleId = r.RuleId,
                    RuleName = r.Rule.Name,
                    IssuedAt = r.IssuedAt,
                    IssuedBy = r.IssuedBy,
                    IssuedByName = r.Issuer.Employee != null ? r.Issuer.Employee.FullName : r.Issuer.Login,
                    Status = r.Status.ToString(),
                    CancelledBy = r.CancelledBy,
                    CancelledByName = r.Canceller != null
                        ? (r.Canceller.Employee != null ? r.Canceller.Employee.FullName : r.Canceller.Login)
                        : null,
                    CancelledAt = r.CancelledAt
                })
                .ToListAsync(cancellationToken);

            return PagedResponseDto<ReprimandDto>.Create(items, totalCount, query.Page, query.PageSize);
        }

        public async Task<ReprimandDto> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        {
            var dto = await _context.Reprimands
                .AsNoTracking()
                .Where(r => r.Id == id)
                .Select(r => new ReprimandDto
                {
                    Id = r.Id,
                    StudentId = r.StudentId,
                    StudentFullName = r.Student.FullName,
                    RuleId = r.RuleId,
                    RuleName = r.Rule.Name,
                    IssuedAt = r.IssuedAt,
                    IssuedBy = r.IssuedBy,
                    IssuedByName = r.Issuer.Employee != null ? r.Issuer.Employee.FullName : r.Issuer.Login,
                    Status = r.Status.ToString(),
                    CancelledBy = r.CancelledBy,
                    CancelledByName = r.Canceller != null
                        ? (r.Canceller.Employee != null ? r.Canceller.Employee.FullName : r.Canceller.Login)
                        : null,
                    CancelledAt = r.CancelledAt
                })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundAppException($"Выговор с идентификатором {id} не найден.");

            return dto;
        }

        public async Task<ReprimandDto> CreateAsync(CreateReprimandRequestDto request, CancellationToken cancellationToken = default)
        {
            var current = _currentUser.RequireUser();

            var studentExists = await _context.Students.AnyAsync(s => s.Id == request.StudentId, cancellationToken);
            if (!studentExists)
            {
                throw new NotFoundAppException($"Студент с идентификатором {request.StudentId} не найден.");
            }

            var rule = await _context.AbsenceRules
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == request.RuleId, cancellationToken)
                ?? throw new NotFoundAppException($"Правило отсутствия с идентификатором {request.RuleId} не найдено.");

            if (!rule.IsActive)
            {
                throw new ConflictAppException($"Правило «{rule.Name}» неактивно, выдача выговора по нему запрещена.");
            }

            var reprimand = new Reprimand
            {
                StudentId = request.StudentId,
                RuleId = request.RuleId,
                IssuedAt = DateTime.UtcNow,
                IssuedBy = current.UserId,
                Status = ReprimandStatus.ACTIVE
            };

            _context.Reprimands.Add(reprimand);
            await _context.SaveChangesAsync(cancellationToken);

            await _audit.LogAsync(AuditActions.ReprimandIssued, nameof(Reprimand), reprimand.Id,
                new { reprimand.StudentId, reprimand.RuleId }, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Выговор {ReprimandId} выдан студенту {StudentId}", reprimand.Id, reprimand.StudentId);

            return await GetByIdAsync(reprimand.Id, cancellationToken);
        }

        public async Task<ReprimandDto> CancelAsync(long id, CancellationToken cancellationToken = default)
        {
            var current = _currentUser.RequireUser();

            var reprimand = await _context.Reprimands
                .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
                ?? throw new NotFoundAppException($"Выговор с идентификатором {id} не найден.");

            if (reprimand.Status == ReprimandStatus.CANCELLED)
            {
                throw new ConflictAppException("Выговор уже отменён.");
            }

            reprimand.Status = ReprimandStatus.CANCELLED;
            reprimand.CancelledBy = current.UserId;
            reprimand.CancelledAt = DateTime.UtcNow;

            await _audit.LogAsync(AuditActions.ReprimandCancelled, nameof(Reprimand), reprimand.Id,
                new { reprimand.StudentId }, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Выговор {ReprimandId} отменён пользователем {UserId}", id, current.UserId);

            return await GetByIdAsync(id, cancellationToken);
        }

        private static ReprimandStatus ParseStatus(string value)
        {
            if (!Enum.TryParse<ReprimandStatus>(value, true, out var status) || !Enum.IsDefined(status))
            {
                throw new ValidationAppException(
                    $"Недопустимый статус выговора: {value}. Допустимые значения: ACTIVE, CANCELLED.");
            }

            return status;
        }
    }
}
