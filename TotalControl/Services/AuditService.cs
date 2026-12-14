using Microsoft.EntityFrameworkCore;
using TotalControl.Context;
using TotalControl.DTOs.Audit;
using TotalControl.DTOs.Common;

namespace TotalControl.Services
{
    /// <summary>Сервис чтения журнала аудита (только чтение).</summary>
    public interface IAuditService
    {
        Task<PagedResponseDto<AuditLogDto>> GetAsync(AuditQueryDto query, CancellationToken cancellationToken = default);

        Task<AuditLogDto> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    }

    public class AuditService : IAuditService
    {
        private readonly ApiContext _context;

        public AuditService(ApiContext context)
        {
            _context = context;
        }

        public async Task<PagedResponseDto<AuditLogDto>> GetAsync(AuditQueryDto query, CancellationToken cancellationToken = default)
        {
            var source = _context.AuditLogs.AsNoTracking();

            if (query.UserId.HasValue)
            {
                source = source.Where(a => a.UserId == query.UserId.Value);
            }

            if (!string.IsNullOrWhiteSpace(query.Action))
            {
                var action = query.Action.Trim();
                source = source.Where(a => a.Action == action);
            }

            if (!string.IsNullOrWhiteSpace(query.EntityType))
            {
                var entityType = query.EntityType.Trim();
                source = source.Where(a => a.EntityType == entityType);
            }

            if (query.From.HasValue)
            {
                var from = query.From.Value.ToUniversalTime();
                source = source.Where(a => a.CreatedAt >= from);
            }

            if (query.To.HasValue)
            {
                var to = query.To.Value.ToUniversalTime();
                source = source.Where(a => a.CreatedAt <= to);
            }

            var totalCount = await source.CountAsync(cancellationToken);

            var items = await source
                .OrderByDescending(a => a.CreatedAt)
                .ThenByDescending(a => a.Id)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .Select(a => new AuditLogDto
                {
                    Id = a.Id,
                    UserId = a.UserId,
                    UserLogin = a.User != null ? a.User.Login : null,
                    Action = a.Action,
                    EntityType = a.EntityType,
                    EntityId = a.EntityId,
                    Details = a.Details,
                    CreatedAt = a.CreatedAt
                })
                .ToListAsync(cancellationToken);

            return PagedResponseDto<AuditLogDto>.Create(items, totalCount, query.Page, query.PageSize);
        }

        public async Task<AuditLogDto> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        {
            return await _context.AuditLogs
                .AsNoTracking()
                .Where(a => a.Id == id)
                .Select(a => new AuditLogDto
                {
                    Id = a.Id,
                    UserId = a.UserId,
                    UserLogin = a.User != null ? a.User.Login : null,
                    Action = a.Action,
                    EntityType = a.EntityType,
                    EntityId = a.EntityId,
                    Details = a.Details,
                    CreatedAt = a.CreatedAt
                })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new Infrastructure.Exceptions.NotFoundAppException($"Запись аудита с идентификатором {id} не найдена.");
        }
    }
}
