using System.ComponentModel.DataAnnotations;
using TotalControl.DTOs.Common;

namespace TotalControl.DTOs.Notifications
{
    /// <summary>Запрос на создание и отправку уведомления.</summary>
    public class CreateNotificationRequestDto
    {
        /// <summary>Идентификатор студента-получателя.</summary>
        /// <example>1</example>
        [Required(ErrorMessage = "Идентификатор студента обязателен.")]
        [Range(1, long.MaxValue, ErrorMessage = "Идентификатор студента должен быть положительным.")]
        public long StudentId { get; set; }

        /// <summary>Тема уведомления.</summary>
        /// <example>Нарушение правил проживания</example>
        [Required(ErrorMessage = "Тема уведомления обязательна.")]
        [StringLength(200, MinimumLength = 3, ErrorMessage = "Тема должна содержать от 3 до 200 символов.")]
        public string Title { get; set; } = null!;

        /// <summary>Текст уведомления.</summary>
        /// <example>Вам выдан выговор за систематическое отсутствие.</example>
        [Required(ErrorMessage = "Текст уведомления обязателен.")]
        [StringLength(4000, MinimumLength = 3, ErrorMessage = "Текст должен содержать от 3 до 4000 символов.")]
        public string Message { get; set; } = null!;
    }

    /// <summary>Сведения об уведомлении.</summary>
    public class NotificationDto
    {
        /// <summary>Идентификатор уведомления.</summary>
        /// <example>1</example>
        public long Id { get; set; }

        /// <summary>Идентификатор студента-получателя.</summary>
        /// <example>1</example>
        public long StudentId { get; set; }

        /// <summary>ФИО студента.</summary>
        /// <example>Иванов Иван Иванович</example>
        public string StudentFullName { get; set; } = null!;

        /// <summary>E-mail получателя, взятый из сущности студента.</summary>
        /// <example>ivanov@example.com</example>
        public string? StudentEmail { get; set; }

        /// <summary>Тема.</summary>
        /// <example>Нарушение правил проживания</example>
        public string Title { get; set; } = null!;

        /// <summary>Текст.</summary>
        public string Message { get; set; } = null!;

        /// <summary>Дата и время создания (UTC).</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Статус доставки: PENDING, SENT, FAILED.</summary>
        /// <example>SENT</example>
        public string DeliveryStatus { get; set; } = null!;
    }

    /// <summary>Параметры фильтрации списка уведомлений.</summary>
    public class NotificationQueryDto : PagedQueryDto
    {
        /// <summary>Фильтр по студенту.</summary>
        /// <example>1</example>
        public long? StudentId { get; set; }

        /// <summary>Фильтр по статусу доставки: PENDING, SENT, FAILED.</summary>
        /// <example>FAILED</example>
        public string? Status { get; set; }

        /// <summary>Поиск по теме или тексту.</summary>
        /// <example>выговор</example>
        public string? Search { get; set; }
    }
}

namespace TotalControl.DTOs.Sync
{
    /// <summary>Сведения о запуске синхронизации студентов.</summary>
    public class SyncRunDto
    {
        /// <summary>Идентификатор записи журнала синхронизации.</summary>
        /// <example>1</example>
        public long Id { get; set; }

        /// <summary>Дата и время начала (UTC).</summary>
        public DateTime StartedAt { get; set; }

        /// <summary>Дата и время завершения (UTC).</summary>
        public DateTime? CompletedAt { get; set; }

        /// <summary>Количество добавленных студентов.</summary>
        /// <example>12</example>
        public int ImportedCount { get; set; }

        /// <summary>Количество обновлённых студентов.</summary>
        /// <example>5</example>
        public int UpdatedCount { get; set; }

        /// <summary>Количество ошибок обработки записей.</summary>
        /// <example>0</example>
        public int ErrorCount { get; set; }

        /// <summary>Статус: RUNNING, SUCCESS, FAILED, PARTIAL.</summary>
        /// <example>SUCCESS</example>
        public string Status { get; set; } = null!;

        /// <summary>Детали выполнения.</summary>
        public string? Details { get; set; }
    }

    /// <summary>Параметры фильтрации истории синхронизаций.</summary>
    public class SyncHistoryQueryDto : PagedQueryDto
    {
        /// <summary>Фильтр по статусу: RUNNING, SUCCESS, FAILED, PARTIAL.</summary>
        /// <example>SUCCESS</example>
        public string? Status { get; set; }

        /// <summary>Начало периода по дате запуска.</summary>
        public DateTime? From { get; set; }

        /// <summary>Конец периода по дате запуска.</summary>
        public DateTime? To { get; set; }
    }
}

namespace TotalControl.DTOs.Audit
{
    /// <summary>Запись журнала аудита.</summary>
    public class AuditLogDto
    {
        /// <summary>Идентификатор записи.</summary>
        /// <example>1</example>
        public long Id { get; set; }

        /// <summary>Идентификатор пользователя, выполнившего действие.</summary>
        public long? UserId { get; set; }

        /// <summary>Логин пользователя, выполнившего действие.</summary>
        /// <example>employee</example>
        public string? UserLogin { get; set; }

        /// <summary>Действие.</summary>
        /// <example>ACCOMMODATION_CREATED</example>
        public string Action { get; set; } = null!;

        /// <summary>Тип сущности.</summary>
        /// <example>Accommodation</example>
        public string EntityType { get; set; } = null!;

        /// <summary>Идентификатор сущности.</summary>
        /// <example>1</example>
        public long? EntityId { get; set; }

        /// <summary>Дополнительные сведения (JSON), без чувствительных данных.</summary>
        public string? Details { get; set; }

        /// <summary>Дата и время события (UTC).</summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>Параметры фильтрации журнала аудита.</summary>
    public class AuditQueryDto : PagedQueryDto
    {
        /// <summary>Фильтр по пользователю.</summary>
        /// <example>1</example>
        public long? UserId { get; set; }

        /// <summary>Фильтр по действию.</summary>
        /// <example>ROUND_CREATED</example>
        public string? Action { get; set; }

        /// <summary>Фильтр по типу сущности.</summary>
        /// <example>Round</example>
        public string? EntityType { get; set; }

        /// <summary>Начало периода (включительно).</summary>
        public DateTime? From { get; set; }

        /// <summary>Конец периода (включительно).</summary>
        public DateTime? To { get; set; }
    }
}
