using Microsoft.EntityFrameworkCore;
using TotalControl.Context;
using TotalControl.DTOs.Common;
using TotalControl.DTOs.Rooms;
using TotalControl.Infrastructure.Audit;
using TotalControl.Infrastructure.Exceptions;
using TotalControl.Models;
using TotalControl.Services.Support;

namespace TotalControl.Services
{
    /// <summary>Сервис комнат общежития.</summary>
    public interface IRoomService
    {
        Task<PagedResponseDto<RoomListItemDto>> GetRoomsAsync(RoomQueryDto query, CancellationToken cancellationToken = default);

        Task<RoomDetailsDto> GetByIdAsync(int roomNumberId, CancellationToken cancellationToken = default);

        Task<PagedResponseDto<RoomStudentDto>> GetStudentsAsync(int roomNumberId, RoomStudentsQueryDto query, CancellationToken cancellationToken = default);

        Task<RoomOccupancyDto> GetOccupancyAsync(int roomNumberId, CancellationToken cancellationToken = default);

        Task<RoomDetailsDto> CreateAsync(CreateRoomRequestDto request, CancellationToken cancellationToken = default);

        Task<RoomDetailsDto> UpdateAsync(int roomNumberId, UpdateRoomRequestDto request, CancellationToken cancellationToken = default);

        Task DeleteAsync(int roomNumberId, CancellationToken cancellationToken = default);
    }

    public class RoomService : IRoomService
    {
        private readonly ApiContext _context;
        private readonly IAuditLogger _audit;

        public RoomService(ApiContext context, IAuditLogger audit)
        {
            _context = context;
            _audit = audit;
        }

        public async Task<PagedResponseDto<RoomListItemDto>> GetRoomsAsync(RoomQueryDto query, CancellationToken cancellationToken = default)
        {
            var placements = AccommodationQueries.CurrentPlacements(_context);

            var occupancy = _context.Rooms
                .AsNoTracking()
                .Select(r => new RoomListItemDto
                {
                    RoomNumberId = r.RoomNumberId,
                    Capacity = r.Capacity,
                    Occupied = placements.Count(p => p.RoomInId == r.RoomNumberId),
                    FreePlaces = r.Capacity - placements.Count(p => p.RoomInId == r.RoomNumberId)
                });

            if (query.RoomNumber.HasValue)
            {
                occupancy = occupancy.Where(r => r.RoomNumberId == query.RoomNumber.Value);
            }

            if (query.HasFreePlaces.HasValue)
            {
                occupancy = query.HasFreePlaces.Value
                    ? occupancy.Where(r => r.FreePlaces > 0)
                    : occupancy.Where(r => r.FreePlaces <= 0);
            }

            var totalCount = await occupancy.CountAsync(cancellationToken);

            var items = await occupancy
                .OrderBy(r => r.RoomNumberId)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync(cancellationToken);

            return PagedResponseDto<RoomListItemDto>.Create(items, totalCount, query.Page, query.PageSize);
        }

        public async Task<RoomDetailsDto> GetByIdAsync(int roomNumberId, CancellationToken cancellationToken = default)
        {
            var room = await _context.Rooms
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.RoomNumberId == roomNumberId, cancellationToken)
                ?? throw new NotFoundAppException($"Комната с номером {roomNumberId} не найдена.");

            var residents = await CurrentResidents(roomNumberId)
                .OrderBy(x => x.Student.FullName)
                .Select(x => new RoomStudentDto
                {
                    Id = x.Student.Id,
                    FullName = x.Student.FullName,
                    GroupName = x.Student.GroupName,
                    Email = x.Student.Email,
                    Status = x.Student.Status.ToString(),
                    CheckDate = x.CheckDate
                })
                .ToListAsync(cancellationToken);

            return new RoomDetailsDto
            {
                RoomNumberId = room.RoomNumberId,
                Capacity = room.Capacity,
                Occupied = residents.Count,
                FreePlaces = Math.Max(0, room.Capacity - residents.Count),
                Students = residents
            };
        }

        public async Task<PagedResponseDto<RoomStudentDto>> GetStudentsAsync(int roomNumberId, RoomStudentsQueryDto query, CancellationToken cancellationToken = default)
        {
            var exists = await _context.Rooms.AnyAsync(r => r.RoomNumberId == roomNumberId, cancellationToken);
            if (!exists)
            {
                throw new NotFoundAppException($"Комната с номером {roomNumberId} не найдена.");
            }

            var residents = CurrentResidents(roomNumberId);
            var totalCount = await residents.CountAsync(cancellationToken);

            var items = await residents
                .OrderBy(x => x.Student.FullName)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .Select(x => new RoomStudentDto
                {
                    Id = x.Student.Id,
                    FullName = x.Student.FullName,
                    GroupName = x.Student.GroupName,
                    Email = x.Student.Email,
                    Status = x.Student.Status.ToString(),
                    CheckDate = x.CheckDate
                })
                .ToListAsync(cancellationToken);

            return PagedResponseDto<RoomStudentDto>.Create(items, totalCount, query.Page, query.PageSize);
        }

        public async Task<RoomOccupancyDto> GetOccupancyAsync(int roomNumberId, CancellationToken cancellationToken = default)
        {
            var capacity = await _context.Rooms
                .AsNoTracking()
                .Where(r => r.RoomNumberId == roomNumberId)
                .Select(r => (int?)r.Capacity)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundAppException($"Комната с номером {roomNumberId} не найдена.");

            var occupied = await AccommodationQueries.CurrentPlacements(_context)
                .CountAsync(p => p.RoomInId == roomNumberId, cancellationToken);

            var freePlaces = Math.Max(0, capacity - occupied);

            return new RoomOccupancyDto
            {
                RoomNumberId = roomNumberId,
                Capacity = capacity,
                Occupied = occupied,
                FreePlaces = freePlaces,
                OccupancyPercent = capacity == 0 ? 0 : Math.Round(occupied * 100.0 / capacity, 2),
                HasFreePlaces = freePlaces > 0
            };
        }

        public async Task<RoomDetailsDto> CreateAsync(CreateRoomRequestDto request, CancellationToken cancellationToken = default)
        {
            var roomNumberId = request.RoomNumberId;

            var exists = await _context.Rooms
                .AnyAsync(r => r.RoomNumberId == roomNumberId, cancellationToken);

            if (exists)
            {
                throw new ConflictAppException($"Комната с номером {roomNumberId} уже существует.");
            }

            var room = new Room
            {
                RoomNumberId = roomNumberId,
                Capacity = request.Capacity
            };

            _context.Rooms.Add(room);
            await _context.SaveChangesAsync(cancellationToken);

            await _audit.LogAsync(AuditActions.RoomCreated, nameof(Room), room.RoomNumberId,
                new { room.RoomNumberId, room.Capacity }, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            return await GetByIdAsync(roomNumberId, cancellationToken);
        }

        public async Task<RoomDetailsDto> UpdateAsync(int roomNumberId, UpdateRoomRequestDto request, CancellationToken cancellationToken = default)
        {
            var room = await _context.Rooms
                .FirstOrDefaultAsync(r => r.RoomNumberId == roomNumberId, cancellationToken)
                ?? throw new NotFoundAppException($"Комната с номером {roomNumberId} не найдена.");

            var occupied = await AccommodationQueries.CurrentPlacements(_context)
                .CountAsync(p => p.RoomInId == roomNumberId, cancellationToken);

            if (request.Capacity < occupied)
            {
                throw new ConflictAppException(
                    $"Нельзя установить вместимость {request.Capacity}: в комнате проживает {occupied}.");
            }

            var previousCapacity = room.Capacity;
            room.Capacity = request.Capacity;

            await _audit.LogAsync(AuditActions.RoomUpdated, nameof(Room), room.RoomNumberId,
                new { PreviousCapacity = previousCapacity, NewCapacity = room.Capacity }, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            return await GetByIdAsync(roomNumberId, cancellationToken);
        }

        public async Task DeleteAsync(int roomNumberId, CancellationToken cancellationToken = default)
        {
            var room = await _context.Rooms
                .FirstOrDefaultAsync(r => r.RoomNumberId == roomNumberId, cancellationToken)
                ?? throw new NotFoundAppException($"Комната с номером {roomNumberId} не найдена.");

            var occupied = await AccommodationQueries.CurrentPlacements(_context)
                .CountAsync(p => p.RoomInId == roomNumberId, cancellationToken);

            if (occupied > 0)
            {
                throw new ConflictAppException(
                    $"Комнату {roomNumberId} нельзя удалить: в ней проживает {occupied}.");
            }

            // История переселений ссылается на комнату, поэтому удаление запрещено, если она упоминается.
            var usedInHistory = await _context.Accommodations
                .AnyAsync(a => a.RoomInId == roomNumberId || a.RoomOutId == roomNumberId, cancellationToken);

            if (usedInHistory)
            {
                throw new ConflictAppException(
                    $"Комнату {roomNumberId} нельзя удалить: по ней есть записи переселений.");
            }

            _context.Rooms.Remove(room);
            await _audit.LogAsync(AuditActions.RoomDeleted, nameof(Room), room.RoomNumberId,
                new { room.RoomNumberId, room.Capacity }, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);
        }

        /// <summary>Студенты, для которых данная комната — последнее переселение.</summary>
        private IQueryable<ResidentRow> CurrentResidents(int roomNumberId) =>
            AccommodationQueries.CurrentPlacements(_context)
                .Where(p => p.RoomInId == roomNumberId)
                .Join(
                    _context.Students.AsNoTracking(),
                    p => p.StudentId,
                    s => s.Id,
                    (p, s) => new ResidentRow { Student = s, CheckDate = p.CheckDate });

        private sealed class ResidentRow
        {
            public Models.Students Student { get; init; } = null!;
            public DateTime CheckDate { get; init; }
        }
    }
}
