using System.Text.Json;
using TotalControl.Context;
using TotalControl.Models;

namespace TotalControl.Infrastructure.Audit
{
    /// <summary>Запись событий в журнал аудита.</summary>
    public interface IAuditLogger
    {
        /// <summary>
        /// Добавляет запись аудита в текущий DbContext (сохранение выполняет вызывающий код).
        /// </summary>
        Task LogAsync(
            string action,
            string entityType,
            long? entityId,
            object? details = null,
            CancellationToken cancellationToken = default);
    }

    public class AuditLogger : IAuditLogger
    {
        private readonly ApiContext _context;
        private readonly Security.ICurrentUserAccessor _currentUser;
        private readonly ILogger<AuditLogger> _logger;

        public AuditLogger(ApiContext context, Security.ICurrentUserAccessor currentUser, ILogger<AuditLogger> logger)
        {
            _context = context;
            _currentUser = currentUser;
            _logger = logger;
        }

        public Task LogAsync(
            string action,
            string entityType,
            long? entityId,
            object? details = null,
            CancellationToken cancellationToken = default)
        {
            var userId = _currentUser.User?.UserId;

            _context.AuditLogs.Add(new AuditLog
            {
                UserId = userId,
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                Details = details is null ? null : JsonSerializer.Serialize(details),
                CreatedAt = DateTime.UtcNow
            });

            _logger.LogInformation(
                "Аудит: {Action} {EntityType}#{EntityId} пользователем {UserId}",
                action, entityType, entityId, userId);

            return Task.CompletedTask;
        }
    }

    /// <summary>Известные действия журнала аудита.</summary>
    public static class AuditActions
    {
        public const string Login = "AUTH_LOGIN";
        public const string LoginFailed = "AUTH_LOGIN_FAILED";
        public const string Logout = "AUTH_LOGOUT";

        public const string RoundCreated = "ROUND_CREATED";
        public const string RoundCompleted = "ROUND_COMPLETED";
        public const string AttendanceRecordAdded = "ATTENDANCE_RECORD_ADDED";
        public const string AttendanceRecordUpdated = "ATTENDANCE_RECORD_UPDATED";

        public const string AccommodationCreated = "ACCOMMODATION_CREATED";

        public const string RoomCreated = "ROOM_CREATED";
        public const string RoomUpdated = "ROOM_UPDATED";
        public const string RoomDeleted = "ROOM_DELETED";

        public const string ReprimandIssued = "REPRIMAND_ISSUED";
        public const string ReprimandCancelled = "REPRIMAND_CANCELLED";

        public const string AbsenceRuleCreated = "ABSENCE_RULE_CREATED";
        public const string AbsenceRuleUpdated = "ABSENCE_RULE_UPDATED";
        public const string AbsenceRuleStatusChanged = "ABSENCE_RULE_STATUS_CHANGED";

        public const string NotificationCreated = "NOTIFICATION_CREATED";
        public const string NotificationResent = "NOTIFICATION_RESENT";

        public const string StudentsSynced = "STUDENTS_SYNCED";
    }
}
