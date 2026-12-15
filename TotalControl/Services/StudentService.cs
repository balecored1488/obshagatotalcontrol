using Microsoft.EntityFrameworkCore;
using TotalControl.Context;
using TotalControl.DTOs.Common;
using TotalControl.DTOs.Students;
using TotalControl.Infrastructure.Exceptions;
using TotalControl.Infrastructure.Security;
using TotalControl.Models;
using TotalControl.Services.Support;

namespace TotalControl.Services
{
    /// <summary>Сервис чтения данных о студентах, их посещаемости, выговорах и уведомлениях.</summary>
    public interface IStudentService
    {
        Task<PagedResponseDto<StudentListItemDto>> GetStudentsAsync(StudentQueryDto query, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<StudentListItemDto>> GetResidentsAsync(CancellationToken cancellationToken = default);

        Task<StudentDetailsDto> GetByIdAsync(long id, CancellationToken cancellationToken = default);

        Task<PagedResponseDto<StudentAttendanceDto>> GetAttendanceAsync(long studentId, StudentAttendanceQueryDto query, CancellationToken cancellationToken = default);

        Task<PagedResponseDto<DTOs.Reprimands.ReprimandDto>> GetReprimandsAsync(long studentId, StudentReprimandsQueryDto query, CancellationToken cancellationToken = default);

        Task<PagedResponseDto<DTOs.Notifications.NotificationDto>> GetNotificationsAsync(long studentId, StudentNotificationsQueryDto query, CancellationToken cancellationToken = default);
    }

    public class StudentService : IStudentService
    {
        private readonly ApiContext _context;
        private readonly ICurrentUserAccessor _currentUser;

        public StudentService(ApiContext context, ICurrentUserAccessor currentUser)
        {
            _context = context;
            _currentUser = currentUser;
        }

        public async Task<PagedResponseDto<StudentListItemDto>> GetStudentsAsync(StudentQueryDto query, CancellationToken cancellationToken = default)
        {
            var students = _context.Students.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(query.Status))
            {
                if (!Enum.TryParse<StudentStatus>(query.Status, true, out var status))
                {
                    throw new ValidationAppException($"Недопустимый статус студента: {query.Status}. Допустимые значения: ACTIVE, INACTIVE, EXPELLED.");
                }

                students = students.Where(s => s.Status == status);
            }

            if (!string.IsNullOrWhiteSpace(query.GroupName))
            {
                var group = query.GroupName.Trim();
                students = students.Where(s => s.GroupName == group);
            }

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var search = query.Search.Trim();
                students = students.Where(s => EF.Functions.Like(s.FullName, $"%{search}%")
                                               || (s.Email != null && EF.Functions.Like(s.Email, $"%{search}%")));
            }

            var placements = AccommodationQueries.CurrentPlacements(_context);

            var projected = students.Select(s => new
            {
                Student = s,
                Placement = placements
                    .Where(p => p.StudentId == s.Id)
                    .Select(p => new { p.RoomInId, p.CheckDate })
                    .FirstOrDefault()
            });

            if (query.RoomNumber.HasValue)
            {
                var roomNumber = query.RoomNumber.Value;
                projected = projected.Where(x => x.Placement != null && x.Placement.RoomInId == roomNumber);
            }

            if (query.IsAccommodated.HasValue)
            {
                projected = query.IsAccommodated.Value
                    ? projected.Where(x => x.Placement != null)
                    : projected.Where(x => x.Placement == null);
            }

            var totalCount = await projected.CountAsync(cancellationToken);

            var items = await projected
                .OrderBy(x => x.Student.FullName)
                .ThenBy(x => x.Student.Id)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .Select(x => new StudentListItemDto
                {
                    Id = x.Student.Id,
                    ExternalStudentId = x.Student.ExternalStudentId,
                    FullName = x.Student.FullName,
                    GroupName = x.Student.GroupName,
                    Email = x.Student.Email,
                    Status = x.Student.Status.ToString(),
                    CurrentRoomNumberId = x.Placement != null ? x.Placement.RoomInId : (int?)null,
                    CurrentRoomCheckDate = x.Placement != null ? x.Placement.CheckDate : (DateTime?)null,
                    SyncedAt = x.Student.SyncedAt
                })
                .ToListAsync(cancellationToken);

            return PagedResponseDto<StudentListItemDto>.Create(items, totalCount, query.Page, query.PageSize);
        }

        public async Task<IReadOnlyList<StudentListItemDto>> GetResidentsAsync(CancellationToken cancellationToken = default)
        {
            var placements = AccommodationQueries.CurrentPlacements(_context);

            // Проживающие — все студенты, у которых есть текущее размещение.
            return await _context.Students
                .AsNoTracking()
                .Join(
                    placements,
                    s => s.Id,
                    p => p.StudentId,
                    (s, p) => new { Student = s, Placement = p })
                .OrderBy(x => x.Placement.RoomInId)
                .ThenBy(x => x.Student.FullName)
                .ThenBy(x => x.Student.Id)
                .Select(x => new StudentListItemDto
                {
                    Id = x.Student.Id,
                    ExternalStudentId = x.Student.ExternalStudentId,
                    FullName = x.Student.FullName,
                    GroupName = x.Student.GroupName,
                    Email = x.Student.Email,
                    Status = x.Student.Status.ToString(),
                    CurrentRoomNumberId = x.Placement.RoomInId,
                    CurrentRoomCheckDate = x.Placement.CheckDate,
                    SyncedAt = x.Student.SyncedAt
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<StudentDetailsDto> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        {
            var student = await _context.Students
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
                ?? throw new NotFoundAppException($"Студент с идентификатором {id} не найден.");

            var placement = await AccommodationQueries.CurrentPlacements(_context)
                .Where(p => p.StudentId == id)
                .Select(p => new { p.RoomInId, p.CheckDate })
                .FirstOrDefaultAsync(cancellationToken);

            int? capacity = null;
            int? occupied = null;

            if (placement is not null)
            {
                capacity = await _context.Rooms
                    .Where(r => r.RoomNumberId == placement.RoomInId)
                    .Select(r => (int?)r.Capacity)
                    .FirstOrDefaultAsync(cancellationToken);

                occupied = await AccommodationQueries.CurrentPlacements(_context)
                    .CountAsync(p => p.RoomInId == placement.RoomInId, cancellationToken);
            }

            var reprimandsCount = await _context.Reprimands.CountAsync(r => r.StudentId == id, cancellationToken);
            var activeReprimandsCount = await _context.Reprimands
                .CountAsync(r => r.StudentId == id && r.Status == ReprimandStatus.ACTIVE, cancellationToken);

            var attendanceRecordsCount = await _context.RoundRecords.CountAsync(r => r.StudentId == id, cancellationToken);
            var absencesCount = await _context.RoundRecords
                .CountAsync(r => r.StudentId == id && r.Status == AttendanceStatus.ABSENT, cancellationToken);

            return new StudentDetailsDto
            {
                Id = student.Id,
                ExternalStudentId = student.ExternalStudentId,
                FullName = student.FullName,
                GroupName = student.GroupName,
                Email = student.Email,
                Status = student.Status.ToString(),
                CurrentRoomNumberId = placement?.RoomInId,
                CurrentRoomCheckDate = placement?.CheckDate,
                SyncedAt = student.SyncedAt,
                CurrentRoomCapacity = capacity,
                CurrentRoomOccupied = occupied,
                HasUserAccount = student.UserId.HasValue,
                ReprimandsCount = reprimandsCount,
                ActiveReprimandsCount = activeReprimandsCount,
                AttendanceRecordsCount = attendanceRecordsCount,
                AbsencesCount = absencesCount
            };
        }

        public async Task<PagedResponseDto<StudentAttendanceDto>> GetAttendanceAsync(long studentId, StudentAttendanceQueryDto query, CancellationToken cancellationToken = default)
        {
            await EnsureStudentExistsAsync(studentId, cancellationToken);

            var records = _context.RoundRecords
                .AsNoTracking()
                .Where(r => r.StudentId == studentId);

            if (!string.IsNullOrWhiteSpace(query.Status))
            {
                if (!Enum.TryParse<AttendanceStatus>(query.Status, true, out var status))
                {
                    throw new ValidationAppException($"Недопустимый статус посещаемости: {query.Status}. Допустимые значения: PRESENT, ABSENT, EXCUSED.");
                }

                records = records.Where(r => r.Status == status);
            }

            if (query.From.HasValue)
            {
                var from = query.From.Value.ToUniversalTime();
                records = records.Where(r => r.RecordedAt >= from);
            }

            if (query.To.HasValue)
            {
                var to = query.To.Value.ToUniversalTime();
                records = records.Where(r => r.RecordedAt <= to);
            }

            var totalCount = await records.CountAsync(cancellationToken);

            var items = await records
                .OrderByDescending(r => r.RecordedAt)
                .ThenByDescending(r => r.Id)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .Select(r => new StudentAttendanceDto
                {
                    RecordId = r.Id,
                    RoundId = r.RoundId,
                    RoundCompletedAt = r.Round.CompletedAt,
                    Status = r.Status.ToString(),
                    RecordedAt = r.RecordedAt
                })
                .ToListAsync(cancellationToken);

            return PagedResponseDto<StudentAttendanceDto>.Create(items, totalCount, query.Page, query.PageSize);
        }

        public async Task<PagedResponseDto<DTOs.Reprimands.ReprimandDto>> GetReprimandsAsync(long studentId, StudentReprimandsQueryDto query, CancellationToken cancellationToken = default)
        {
            await EnsureStudentExistsAsync(studentId, cancellationToken);

            var reprimands = _context.Reprimands
                .AsNoTracking()
                .Where(r => r.StudentId == studentId);

            if (!string.IsNullOrWhiteSpace(query.Status))
            {
                if (!Enum.TryParse<ReprimandStatus>(query.Status, true, out var status))
                {
                    throw new ValidationAppException($"Недопустимый статус выговора: {query.Status}. Допустимые значения: ACTIVE, CANCELLED.");
                }

                reprimands = reprimands.Where(r => r.Status == status);
            }

            var totalCount = await reprimands.CountAsync(cancellationToken);

            var items = await reprimands
                .OrderByDescending(r => r.IssuedAt)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .Select(r => new DTOs.Reprimands.ReprimandDto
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

            return PagedResponseDto<DTOs.Reprimands.ReprimandDto>.Create(items, totalCount, query.Page, query.PageSize);
        }

        public async Task<PagedResponseDto<DTOs.Notifications.NotificationDto>> GetNotificationsAsync(long studentId, StudentNotificationsQueryDto query, CancellationToken cancellationToken = default)
        {
            await EnsureStudentExistsAsync(studentId, cancellationToken);

            var notifications = _context.Notifications
                .AsNoTracking()
                .Where(n => n.StudentId == studentId);

            if (!string.IsNullOrWhiteSpace(query.Status))
            {
                if (!Enum.TryParse<NotificationStatus>(query.Status, true, out var status))
                {
                    throw new ValidationAppException($"Недопустимый статус доставки: {query.Status}. Допустимые значения: PENDING, SENT, FAILED.");
                }

                notifications = notifications.Where(n => n.DeliveryStatus == status);
            }

            var totalCount = await notifications.CountAsync(cancellationToken);

            var items = await notifications
                .OrderByDescending(n => n.CreatedAt)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .Select(n => new DTOs.Notifications.NotificationDto
                {
                    Id = n.Id,
                    StudentId = n.StudentId,
                    StudentFullName = n.Student.FullName,
                    StudentEmail = n.Student.Email,
                    Title = n.Title,
                    Message = n.Message,
                    CreatedAt = n.CreatedAt,
                    DeliveryStatus = n.DeliveryStatus.ToString()
                })
                .ToListAsync(cancellationToken);

            return PagedResponseDto<DTOs.Notifications.NotificationDto>.Create(items, totalCount, query.Page, query.PageSize);
        }

        private async Task EnsureStudentExistsAsync(long studentId, CancellationToken cancellationToken)
        {
            var exists = await _context.Students.AnyAsync(s => s.Id == studentId, cancellationToken);
            if (!exists)
            {
                throw new NotFoundAppException($"Студент с идентификатором {studentId} не найден.");
            }
        }
    }
}
