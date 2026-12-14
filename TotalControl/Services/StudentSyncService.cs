using Microsoft.EntityFrameworkCore;
using TotalControl.Context;
using TotalControl.DTOs.Common;
using TotalControl.DTOs.Sync;
using TotalControl.Infrastructure.Audit;
using TotalControl.Infrastructure.Clients;
using TotalControl.Infrastructure.Exceptions;
using TotalControl.Infrastructure.ExternalApi;
using TotalControl.Models;

namespace TotalControl.Services
{
    /// <summary>Сервис синхронизации студентов с внешней системой.</summary>
    public interface IStudentSyncService
    {
        Task<SyncRunDto> SyncAsync(CancellationToken cancellationToken = default);

        Task<PagedResponseDto<SyncRunDto>> GetHistoryAsync(SyncHistoryQueryDto query, CancellationToken cancellationToken = default);

        Task<SyncRunDto> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    }

    public class StudentSyncService : IStudentSyncService
    {
        private const int DetailsLimit = 8000;

        private readonly ApiContext _context;
        private readonly IExternalStudentApiClient _client;
        private readonly IAuditLogger _audit;
        private readonly ILogger<StudentSyncService> _logger;

        public StudentSyncService(
            ApiContext context,
            IExternalStudentApiClient client,
            IAuditLogger audit,
            ILogger<StudentSyncService> logger)
        {
            _context = context;
            _client = client;
            _audit = audit;
            _logger = logger;
        }

        public async Task<SyncRunDto> SyncAsync(CancellationToken cancellationToken = default)
        {
            var log = new StudentSyncLog
            {
                StartedAt = DateTime.UtcNow,
                Status = SyncStatus.RUNNING
            };

            _context.StudentSyncLogs.Add(log);
            await _context.SaveChangesAsync(cancellationToken);

            ExternalStudentsFetchResult fetched;
            try
            {
                fetched = await _client.FetchStudentsAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Синхронизация студентов не выполнена: внешняя система недоступна");

                log.CompletedAt = DateTime.UtcNow;
                log.Status = SyncStatus.FAILED;
                log.Details = Truncate($"Внешняя система недоступна: {ex.Message}");

                await _audit.LogAsync(AuditActions.StudentsSynced, nameof(StudentSyncLog), log.Id,
                    new { Result = "FAILED", Reason = ex.Message }, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);

                throw;
            }

            var imported = 0;
            var updated = 0;
            var errors = 0;
            var warnings = new List<string>(fetched.Warnings);
            var now = DateTime.UtcNow;

            var existing = await _context.Students
                .ToDictionaryAsync(s => s.ExternalStudentId, StringComparer.Ordinal, cancellationToken);

            foreach (var record in fetched.Students)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    if (existing.TryGetValue(record.ExternalStudentId, out var student))
                    {
                        var changed = false;

                        if (!string.Equals(student.FullName, record.FullName, StringComparison.Ordinal))
                        {
                            student.FullName = record.FullName;
                            changed = true;
                        }

                        if (!string.Equals(student.Email, record.Email, StringComparison.OrdinalIgnoreCase))
                        {
                            student.Email = record.Email;
                            changed = true;
                        }

                        if (!string.Equals(student.GroupName, record.GroupName, StringComparison.Ordinal))
                        {
                            student.GroupName = record.GroupName;
                            changed = true;
                        }

                        if (changed)
                        {
                            updated++;
                        }

                        student.SyncedAt = now;
                    }
                    else
                    {
                        var created = new Students
                        {
                            ExternalStudentId = record.ExternalStudentId,
                            FullName = record.FullName,
                            Email = record.Email,
                            GroupName = record.GroupName,
                            Status = StudentStatus.ACTIVE,
                            SyncedAt = now
                        };

                        _context.Students.Add(created);
                        existing[record.ExternalStudentId] = created;
                        imported++;
                    }
                }
                catch (Exception ex)
                {
                    errors++;
                    if (warnings.Count < 50)
                    {
                        warnings.Add($"Ошибка обработки студента {record.ExternalStudentId}: {ex.Message}");
                    }
                }
            }

            log.CompletedAt = DateTime.UtcNow;
            log.ImportedCount = imported;
            log.UpdatedCount = updated;
            log.ErrorCount = errors;
            log.Status = errors > 0
                ? SyncStatus.PARTIAL
                : SyncStatus.SUCCESS;

            var summary =
                $"Получено из внешней системы: {fetched.ReceivedCount}; страниц: {fetched.PagesLoaded}; " +
                $"добавлено: {imported}; обновлено: {updated}; пропущено: {fetched.SkippedCount}; ошибок: {errors}.";

            log.Details = Truncate(warnings.Count == 0
                ? summary
                : summary + Environment.NewLine + string.Join(Environment.NewLine, warnings));

            await _audit.LogAsync(AuditActions.StudentsSynced, nameof(StudentSyncLog), log.Id,
                new { imported, updated, errors, fetched.ReceivedCount, fetched.SkippedCount },
                cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            return Map(log);
        }

        public async Task<PagedResponseDto<SyncRunDto>> GetHistoryAsync(SyncHistoryQueryDto query, CancellationToken cancellationToken = default)
        {
            var source = _context.StudentSyncLogs.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(query.Status))
            {
                if (!Enum.TryParse<SyncStatus>(query.Status, true, out var status))
                {
                    throw new ValidationAppException($"Недопустимый статус синхронизации: {query.Status}.");
                }

                source = source.Where(l => l.Status == status);
            }

            if (query.From.HasValue)
            {
                var from = query.From.Value.ToUniversalTime();
                source = source.Where(l => l.StartedAt >= from);
            }

            if (query.To.HasValue)
            {
                var to = query.To.Value.ToUniversalTime();
                source = source.Where(l => l.StartedAt <= to);
            }

            var totalCount = await source.CountAsync(cancellationToken);

            var items = await source
                .OrderByDescending(l => l.StartedAt)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .Select(l => new SyncRunDto
                {
                    Id = l.Id,
                    StartedAt = l.StartedAt,
                    CompletedAt = l.CompletedAt,
                    ImportedCount = l.ImportedCount,
                    UpdatedCount = l.UpdatedCount,
                    ErrorCount = l.ErrorCount,
                    Status = l.Status.ToString(),
                    Details = l.Details
                })
                .ToListAsync(cancellationToken);

            return PagedResponseDto<SyncRunDto>.Create(items, totalCount, query.Page, query.PageSize);
        }

        public async Task<SyncRunDto> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        {
            var log = await _context.StudentSyncLogs
                .AsNoTracking()
                .FirstOrDefaultAsync(l => l.Id == id, cancellationToken)
                ?? throw new NotFoundAppException($"Запись синхронизации с идентификатором {id} не найдена.");

            return Map(log);
        }

        private static SyncRunDto Map(StudentSyncLog log) => new()
        {
            Id = log.Id,
            StartedAt = log.StartedAt,
            CompletedAt = log.CompletedAt,
            ImportedCount = log.ImportedCount,
            UpdatedCount = log.UpdatedCount,
            ErrorCount = log.ErrorCount,
            Status = log.Status.ToString(),
            Details = log.Details
        };

        private static string Truncate(string value) =>
            value.Length <= DetailsLimit ? value : value[..DetailsLimit] + "…";
    }
}
