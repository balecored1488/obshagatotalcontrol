using Microsoft.EntityFrameworkCore;
using TotalControl.Context;
using TotalControl.DTOs.Common;
using TotalControl.DTOs.Rounds;
using TotalControl.Infrastructure.Audit;
using TotalControl.Infrastructure.Exceptions;
using TotalControl.Infrastructure.Security;
using TotalControl.Models;
using TotalControl.Services.Support;

namespace TotalControl.Services
{
    /// <summary>Сервис обходов и отметок посещаемости.</summary>
    public interface IRoundService
    {
        Task<PagedResponseDto<RoundDto>> GetAsync(RoundQueryDto query, CancellationToken cancellationToken = default);

        Task<RoundDetailsDto> GetByIdAsync(long id, CancellationToken cancellationToken = default);

        Task<RoundDto> CreateAsync(CreateRoundRequestDto request, CancellationToken cancellationToken = default);

        Task<PagedResponseDto<RoundRecordDto>> GetRecordsAsync(long roundId, RoundRecordQueryDto query, CancellationToken cancellationToken = default);

        Task<RoundRecordDto> AddRecordAsync(long roundId, CreateRoundRecordRequestDto request, CancellationToken cancellationToken = default);

        Task<RoundRecordDto> UpdateRecordAsync(long roundId, long recordId, UpdateRoundRecordRequestDto request, CancellationToken cancellationToken = default);

        Task<RoundDetailsDto> CompleteAsync(long roundId, CancellationToken cancellationToken = default);
    }

    public class RoundService : IRoundService
    {
        private readonly ApiContext _context;
        private readonly ICurrentUserAccessor _currentUser;
        private readonly IAuditLogger _audit;
        private readonly ILogger<RoundService> _logger;

        public RoundService(
            ApiContext context,
            ICurrentUserAccessor currentUser,
            IAuditLogger audit,
            ILogger<RoundService> logger)
        {
            _context = context;
            _currentUser = currentUser;
            _audit = audit;
            _logger = logger;
        }

        public async Task<PagedResponseDto<RoundDto>> GetAsync(RoundQueryDto query, CancellationToken cancellationToken = default)
        {
            var source = _context.Rounds.AsNoTracking();

            if (query.IsCompleted.HasValue)
            {
                source = query.IsCompleted.Value
                    ? source.Where(r => r.CompletedAt != null)
                    : source.Where(r => r.CompletedAt == null);
            }

            if (query.ConductedBy.HasValue)
            {
                source = source.Where(r => r.ConductedBy == query.ConductedBy.Value);
            }

            if (query.From.HasValue)
            {
                var from = query.From.Value.ToUniversalTime();
                source = source.Where(r => r.CompletedAt != null && r.CompletedAt >= from);
            }

            if (query.To.HasValue)
            {
                var to = query.To.Value.ToUniversalTime();
                source = source.Where(r => r.CompletedAt != null && r.CompletedAt <= to);
            }

            var totalCount = await source.CountAsync(cancellationToken);

            var items = await source
                .OrderByDescending(r => r.CompletedAt)
                .ThenByDescending(r => r.Id)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .Select(r => new RoundDto
                {
                    Id = r.Id,
                    ConductedBy = r.ConductedBy,
                    ConductedByName = r.ConductedByUser.Employee != null
                        ? r.ConductedByUser.Employee.FullName
                        : r.ConductedByUser.Login,
                    CompletedAt = r.CompletedAt,
                    IsCompleted = r.CompletedAt != null,
                    RecordsCount = r.Records.Count,
                    LastRecordedAt = r.Records.Select(x => (DateTime?)x.RecordedAt).Max()
                })
                .ToListAsync(cancellationToken);

            return PagedResponseDto<RoundDto>.Create(items, totalCount, query.Page, query.PageSize);
        }

        public async Task<RoundDetailsDto> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        {
            var round = await _context.Rounds
                .AsNoTracking()
                .Where(r => r.Id == id)
                .Select(r => new RoundDetailsDto
                {
                    Id = r.Id,
                    ConductedBy = r.ConductedBy,
                    ConductedByName = r.ConductedByUser.Employee != null
                        ? r.ConductedByUser.Employee.FullName
                        : r.ConductedByUser.Login,
                    CompletedAt = r.CompletedAt,
                    IsCompleted = r.CompletedAt != null,
                    RecordsCount = r.Records.Count,
                    LastRecordedAt = r.Records.Select(x => (DateTime?)x.RecordedAt).Max(),
                    PresentCount = r.Records.Count(x => x.Status == AttendanceStatus.PRESENT),
                    AbsentCount = r.Records.Count(x => x.Status == AttendanceStatus.ABSENT),
                    ExcusedCount = r.Records.Count(x => x.Status == AttendanceStatus.EXCUSED)
                })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundAppException($"Обход с идентификатором {id} не найден.");

            return round;
        }

        public async Task<RoundDto> CreateAsync(CreateRoundRequestDto request, CancellationToken cancellationToken = default)
        {
            var current = _currentUser.RequireUser();

            var round = new Round
            {
                ConductedBy = current.UserId,
                CompletedAt = null
            };

            _context.Rounds.Add(round);
            await _context.SaveChangesAsync(cancellationToken);

            await _audit.LogAsync(AuditActions.RoundCreated, nameof(Round), round.Id,
                new { round.ConductedBy }, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Создан обход {RoundId} пользователем {UserId}", round.Id, current.UserId);

            var dto = await GetByIdAsync(round.Id, cancellationToken);

            return new RoundDto
            {
                Id = dto.Id,
                ConductedBy = dto.ConductedBy,
                ConductedByName = dto.ConductedByName,
                CompletedAt = dto.CompletedAt,
                IsCompleted = dto.IsCompleted,
                RecordsCount = dto.RecordsCount,
                LastRecordedAt = dto.LastRecordedAt
            };
        }

        public async Task<PagedResponseDto<RoundRecordDto>> GetRecordsAsync(long roundId, RoundRecordQueryDto query, CancellationToken cancellationToken = default)
        {
            await EnsureRoundExistsAsync(roundId, cancellationToken);

            var records = _context.RoundRecords
                .AsNoTracking()
                .Where(r => r.RoundId == roundId);

            if (!string.IsNullOrWhiteSpace(query.Status))
            {
                var status = ParseAttendanceStatus(query.Status);
                records = records.Where(r => r.Status == status);
            }

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var search = query.Search.Trim();
                records = records.Where(r => EF.Functions.Like(r.Student.FullName, $"%{search}%"));
            }

            var totalCount = await records.CountAsync(cancellationToken);

            var page = query.Page;
            var pageSize = query.PageSize;

            var rows = await records
                .OrderBy(r => r.Student.FullName)
                .ThenBy(r => r.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(r => new
                {
                    r.Id,
                    r.RoundId,
                    r.StudentId,
                    StudentFullName = r.Student.FullName,
                    r.Student.GroupName,
                    r.Status,
                    r.RecordedAt
                })
                .ToListAsync(cancellationToken);

            var studentIds = rows.Select(r => r.StudentId).ToList();

            var placements = await AccommodationQueries.CurrentPlacements(_context)
                .Where(p => studentIds.Contains(p.StudentId))
                .ToDictionaryAsync(p => p.StudentId, p => p.RoomInId, cancellationToken);

            var items = rows.Select(r => new RoundRecordDto
            {
                Id = r.Id,
                RoundId = r.RoundId,
                StudentId = r.StudentId,
                StudentFullName = r.StudentFullName,
                GroupName = r.GroupName,
                RoomNumberId = placements.TryGetValue(r.StudentId, out var room) ? room : null,
                Status = r.Status.ToString(),
                RecordedAt = r.RecordedAt
            }).ToList();

            return PagedResponseDto<RoundRecordDto>.Create(items, totalCount, page, pageSize);
        }

        public async Task<RoundRecordDto> AddRecordAsync(long roundId, CreateRoundRecordRequestDto request, CancellationToken cancellationToken = default)
        {
            var round = await _context.Rounds
                .FirstOrDefaultAsync(r => r.Id == roundId, cancellationToken)
                ?? throw new NotFoundAppException($"Обход с идентификатором {roundId} не найден.");

            if (round.CompletedAt is not null)
            {
                throw new ConflictAppException("Обход уже завершён, добавление отметок запрещено.");
            }

            var student = await _context.Students
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == request.StudentId, cancellationToken)
                ?? throw new NotFoundAppException($"Студент с идентификатором {request.StudentId} не найден.");

            var status = ParseAttendanceStatus(request.Status);

            var duplicate = await _context.RoundRecords
                .AnyAsync(r => r.RoundId == roundId && r.StudentId == request.StudentId, cancellationToken);

            if (duplicate)
            {
                throw new ConflictAppException(
                    $"Для студента {request.StudentId} в обходе {roundId} уже существует отметка.");
            }

            var record = new RoundRecords
            {
                RoundId = roundId,
                StudentId = request.StudentId,
                Status = status,
                RecordedAt = DateTime.UtcNow
            };

            _context.RoundRecords.Add(record);
            await _context.SaveChangesAsync(cancellationToken);

            await _audit.LogAsync(AuditActions.AttendanceRecordAdded, nameof(RoundRecords), record.Id,
                new { record.RoundId, record.StudentId, Status = status.ToString() }, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            var room = await AccommodationQueries.CurrentPlacements(_context)
                .Where(p => p.StudentId == student.Id)
                .Select(p => (int?)p.RoomInId)
                .FirstOrDefaultAsync(cancellationToken);

            return new RoundRecordDto
            {
                Id = record.Id,
                RoundId = record.RoundId,
                StudentId = record.StudentId,
                StudentFullName = student.FullName,
                GroupName = student.GroupName,
                RoomNumberId = room,
                Status = record.Status.ToString(),
                RecordedAt = record.RecordedAt
            };
        }

        public async Task<RoundRecordDto> UpdateRecordAsync(long roundId, long recordId, UpdateRoundRecordRequestDto request, CancellationToken cancellationToken = default)
        {
            var round = await _context.Rounds
                .FirstOrDefaultAsync(r => r.Id == roundId, cancellationToken)
                ?? throw new NotFoundAppException($"Обход с идентификатором {roundId} не найден.");

            if (round.CompletedAt is not null)
            {
                throw new ConflictAppException("Обход уже завершён, изменение отметок запрещено.");
            }

            var record = await _context.RoundRecords
                .Include(r => r.Student)
                .FirstOrDefaultAsync(r => r.Id == recordId && r.RoundId == roundId, cancellationToken)
                ?? throw new NotFoundAppException($"Отметка с идентификатором {recordId} в обходе {roundId} не найдена.");

            var status = ParseAttendanceStatus(request.Status);
            var oldStatus = record.Status;

            record.Status = status;
            record.RecordedAt = DateTime.UtcNow;

            await _audit.LogAsync(AuditActions.AttendanceRecordUpdated, nameof(RoundRecords), record.Id,
                new { record.RoundId, record.StudentId, OldStatus = oldStatus.ToString(), NewStatus = status.ToString() },
                cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            var room = await AccommodationQueries.CurrentPlacements(_context)
                .Where(p => p.StudentId == record.StudentId)
                .Select(p => (int?)p.RoomInId)
                .FirstOrDefaultAsync(cancellationToken);

            return new RoundRecordDto
            {
                Id = record.Id,
                RoundId = record.RoundId,
                StudentId = record.StudentId,
                StudentFullName = record.Student.FullName,
                GroupName = record.Student.GroupName,
                RoomNumberId = room,
                Status = record.Status.ToString(),
                RecordedAt = record.RecordedAt
            };
        }

        public async Task<RoundDetailsDto> CompleteAsync(long roundId, CancellationToken cancellationToken = default)
        {
            var round = await _context.Rounds
                .FirstOrDefaultAsync(r => r.Id == roundId, cancellationToken)
                ?? throw new NotFoundAppException($"Обход с идентификатором {roundId} не найден.");

            if (round.CompletedAt is not null)
            {
                throw new ConflictAppException("Обход уже завершён.");
            }

            var recordsCount = await _context.RoundRecords.CountAsync(r => r.RoundId == roundId, cancellationToken);
            if (recordsCount == 0)
            {
                throw new ConflictAppException("Нельзя завершить обход без отметок посещаемости.");
            }

            round.CompletedAt = DateTime.UtcNow;

            await _audit.LogAsync(AuditActions.RoundCompleted, nameof(Round), round.Id,
                new { RecordsCount = recordsCount }, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Обход {RoundId} завершён, отметок: {Count}", roundId, recordsCount);

            return await GetByIdAsync(roundId, cancellationToken);
        }

        private async Task EnsureRoundExistsAsync(long roundId, CancellationToken cancellationToken)
        {
            var exists = await _context.Rounds.AnyAsync(r => r.Id == roundId, cancellationToken);
            if (!exists)
            {
                throw new NotFoundAppException($"Обход с идентификатором {roundId} не найден.");
            }
        }

        private static AttendanceStatus ParseAttendanceStatus(string value)
        {
            if (!Enum.TryParse<AttendanceStatus>(value, true, out var status) ||
                !Enum.IsDefined(status))
            {
                throw new ValidationAppException(
                    $"Недопустимый статус посещаемости: {value}. Допустимые значения: PRESENT, ABSENT, EXCUSED.");
            }

            return status;
        }
    }
}
