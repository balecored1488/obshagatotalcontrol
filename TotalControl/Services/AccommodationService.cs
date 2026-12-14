using Microsoft.EntityFrameworkCore;
using TotalControl.Context;
using TotalControl.DTOs.Accommodations;
using TotalControl.DTOs.Common;
using TotalControl.DTOs.Students;
using TotalControl.Infrastructure.Audit;
using TotalControl.Infrastructure.Exceptions;
using TotalControl.Infrastructure.Security;
using TotalControl.Models;
using TotalControl.Services.Support;

namespace TotalControl.Services
{
    /// <summary>Сервис переселений студентов.</summary>
    public interface IAccommodationService
    {
        Task<PagedResponseDto<AccommodationDto>> GetAsync(AccommodationQueryDto query, CancellationToken cancellationToken = default);

        Task<AccommodationDto> GetByIdAsync(long id, CancellationToken cancellationToken = default);

        Task<AccommodationDto> CreateAsync(CreateAccommodationRequestDto request, CancellationToken cancellationToken = default);

        Task<PagedResponseDto<AccommodationDto>> GetByStudentAsync(long studentId, StudentAccommodationsQueryDto query, CancellationToken cancellationToken = default);
    }

    public class AccommodationService : IAccommodationService
    {
        private readonly ApiContext _context;
        private readonly ICurrentUserAccessor _currentUser;
        private readonly IAuditLogger _audit;
        private readonly ILogger<AccommodationService> _logger;

        public AccommodationService(
            ApiContext context,
            ICurrentUserAccessor currentUser,
            IAuditLogger audit,
            ILogger<AccommodationService> logger)
        {
            _context = context;
            _currentUser = currentUser;
            _audit = audit;
            _logger = logger;
        }

        public async Task<PagedResponseDto<AccommodationDto>> GetAsync(AccommodationQueryDto query, CancellationToken cancellationToken = default)
        {
            var source = _context.Accommodations.AsNoTracking();

            if (query.StudentId.HasValue)
            {
                source = source.Where(a => a.StudentId == query.StudentId.Value);
            }

            if (query.RoomInId.HasValue)
            {
                source = source.Where(a => a.RoomInId == query.RoomInId.Value);
            }

            if (query.From.HasValue)
            {
                var from = query.From.Value.Date;
                source = source.Where(a => a.CheckDate >= from);
            }

            if (query.To.HasValue)
            {
                var to = query.To.Value.Date;
                source = source.Where(a => a.CheckDate <= to);
            }

            return await Project(source, query, cancellationToken);
        }

        public async Task<AccommodationDto> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        {
            var item = await Project(_context.Accommodations.AsNoTracking().Where(a => a.Id == id), null, cancellationToken);
            return item.Items.FirstOrDefault()
                   ?? throw new NotFoundAppException($"Переселение с идентификатором {id} не найдено.");
        }

        public async Task<PagedResponseDto<AccommodationDto>> GetByStudentAsync(long studentId, StudentAccommodationsQueryDto query, CancellationToken cancellationToken = default)
        {
            var exists = await _context.Students.AnyAsync(s => s.Id == studentId, cancellationToken);
            if (!exists)
            {
                throw new NotFoundAppException($"Студент с идентификатором {studentId} не найден.");
            }

            var source = _context.Accommodations
                .AsNoTracking()
                .Where(a => a.StudentId == studentId);

            return await Project(source, query, cancellationToken);
        }

        public async Task<AccommodationDto> CreateAsync(CreateAccommodationRequestDto request, CancellationToken cancellationToken = default)
        {
            var current = _currentUser.RequireUser();

            // Повторяемая стратегия MySQL несовместима с явной транзакцией,
            // поэтому вся операция выполняется как единый повторяемый блок.
            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

                try
                {
                    var student = await _context.Students
                        .FirstOrDefaultAsync(s => s.Id == request.StudentId, cancellationToken)
                        ?? throw new NotFoundAppException($"Студент с идентификатором {request.StudentId} не найден.");

                    var room = await _context.Rooms
                        .FirstOrDefaultAsync(r => r.RoomNumberId == request.RoomNumberId, cancellationToken)
                        ?? throw new NotFoundAppException($"Комната с номером {request.RoomNumberId} не найдена.");

                    if (student.Status == StudentStatus.EXPELLED)
                    {
                        throw new ConflictAppException("Отчисленного студента нельзя переселить в общежитие.");
                    }

                    var currentPlacement = await AccommodationQueries.CurrentPlacements(_context)
                        .Where(p => p.StudentId == student.Id)
                        .Select(p => new { p.RoomInId })
                        .FirstOrDefaultAsync(cancellationToken);

                    var roomOutId = currentPlacement?.RoomInId;

                    if (roomOutId == room.RoomNumberId)
                    {
                        throw new ConflictAppException($"Студент уже проживает в комнате {room.RoomNumberId}.");
                    }

                    // Блокировка строки комнаты сериализует параллельные заселения,
                    // чтобы вместимость не была превышена гонкой запросов.
                    await _context.Database.ExecuteSqlAsync(
                        $"SELECT room_number_id FROM rooms WHERE room_number_id = {room.RoomNumberId} FOR UPDATE",
                        cancellationToken);

                    var occupiedInTarget = await AccommodationQueries.CurrentPlacements(_context)
                        .CountAsync(p => p.RoomInId == room.RoomNumberId, cancellationToken);

                    if (occupiedInTarget >= room.Capacity)
                    {
                        throw new ConflictAppException(
                            $"Комната {room.RoomNumberId} заполнена: вместимость {room.Capacity}, проживает {occupiedInTarget}.");
                    }

                    var accommodation = new Accommodation
                    {
                        StudentId = student.Id,
                        RoomOutId = roomOutId,
                        RoomInId = room.RoomNumberId,
                        CheckDate = NormalizeDate(request.CheckDate),
                        CreatedBy = current.UserId
                    };

                    _context.Accommodations.Add(accommodation);
                    await _context.SaveChangesAsync(cancellationToken);

                    await _audit.LogAsync(
                        AuditActions.AccommodationCreated,
                        nameof(Accommodation),
                        accommodation.Id,
                        new
                        {
                            accommodation.StudentId,
                            RoomOutId = accommodation.RoomOutId,
                            RoomInId = accommodation.RoomInId,
                            CheckDate = accommodation.CheckDate.ToString("yyyy-MM-dd")
                        },
                        cancellationToken);

                    await _context.SaveChangesAsync(cancellationToken);
                    await transaction.CommitAsync(cancellationToken);

                    _logger.LogInformation(
                        "Студент {StudentId} переселен из комнаты {RoomOut} в {RoomIn}",
                        student.Id, roomOutId, room.RoomNumberId);

                    var dto = await Project(
                        _context.Accommodations.AsNoTracking().Where(a => a.Id == accommodation.Id),
                        null,
                        cancellationToken);

                    return dto.Items.Single();
                }
                catch
                {
                    await transaction.RollbackAsync(cancellationToken);
                    throw;
                }
            });
        }

        private static DateTime NormalizeDate(DateTime? value)
        {
            var date = (value ?? DateTime.UtcNow).ToUniversalTime();
            return date.Date;
        }

        private static async Task<PagedResponseDto<AccommodationDto>> Project(
            IQueryable<Accommodation> source,
            PagedQueryDto? query,
            CancellationToken cancellationToken)
        {
            var totalCount = await source.CountAsync(cancellationToken);

            var page = query?.Page ?? 1;
            var pageSize = query?.PageSize ?? int.MaxValue;

            var items = await source
                .OrderByDescending(a => a.CheckDate)
                .ThenByDescending(a => a.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(a => new AccommodationDto
                {
                    Id = a.Id,
                    StudentId = a.StudentId,
                    StudentFullName = a.Student.FullName,
                    RoomOutId = a.RoomOutId,
                    RoomInId = a.RoomInId,
                    CheckDate = a.CheckDate,
                    CreatedBy = a.CreatedBy,
                    CreatedByName = a.Creator.Employee != null ? a.Creator.Employee.FullName : a.Creator.Login
                })
                .ToListAsync(cancellationToken);

            return PagedResponseDto<AccommodationDto>.Create(items, totalCount, page, pageSize == int.MaxValue ? totalCount : pageSize);
        }
    }
}
