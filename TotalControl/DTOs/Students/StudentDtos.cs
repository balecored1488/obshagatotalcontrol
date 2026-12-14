using TotalControl.DTOs.Common;

namespace TotalControl.DTOs.Students
{
    /// <summary>Параметры фильтрации списка студентов.</summary>
    public class StudentQueryDto : PagedQueryDto
    {
        /// <summary>Фильтр по номеру комнаты текущего проживания.</summary>
        /// <example>101</example>
        public int? RoomNumber { get; set; }

        /// <summary>Фильтр по учебной группе (точное совпадение).</summary>
        /// <example>ИС-21</example>
        public string? GroupName { get; set; }

        /// <summary>Фильтр по статусу: ACTIVE, INACTIVE, EXPELLED.</summary>
        /// <example>ACTIVE</example>
        public string? Status { get; set; }

        /// <summary>Поиск по ФИО или e-mail.</summary>
        /// <example>Иванов</example>
        public string? Search { get; set; }

        /// <summary>Только студенты, проживающие в общежитии в данный момент.</summary>
        /// <example>true</example>
        public bool? IsAccommodated { get; set; }
    }

    /// <summary>Краткие сведения о студенте.</summary>
    public class StudentListItemDto
    {
        /// <summary>Локальный идентификатор.</summary>
        /// <example>1</example>
        public long Id { get; set; }

        /// <summary>Идентификатор студента во внешней системе.</summary>
        /// <example>152</example>
        public string ExternalStudentId { get; set; } = null!;

        /// <summary>ФИО.</summary>
        /// <example>Иванов Иван Иванович</example>
        public string FullName { get; set; } = null!;

        /// <summary>Учебная группа.</summary>
        /// <example>ИС-21</example>
        public string? GroupName { get; set; }

        /// <summary>E-mail.</summary>
        /// <example>ivanov@example.com</example>
        public string? Email { get; set; }

        /// <summary>Статус студента.</summary>
        /// <example>ACTIVE</example>
        public string Status { get; set; } = null!;

        /// <summary>Номер комнаты текущего проживания (null — студент не заселён).</summary>
        /// <example>101</example>
        public int? CurrentRoomNumberId { get; set; }

        /// <summary>Дата текущего заселения (UTC).</summary>
        public DateTime? CurrentRoomCheckDate { get; set; }

        /// <summary>Дата последней синхронизации с внешней системой (UTC).</summary>
        public DateTime? SyncedAt { get; set; }
    }

    /// <summary>Подробные сведения о студенте.</summary>
    public class StudentDetailsDto : StudentListItemDto
    {
        /// <summary>Вместимость комнаты текущего проживания.</summary>
        /// <example>3</example>
        public int? CurrentRoomCapacity { get; set; }

        /// <summary>Количество проживающих в комнате текущего проживания.</summary>
        /// <example>2</example>
        public int? CurrentRoomOccupied { get; set; }

        /// <summary>Есть ли у студента учётная запись для входа.</summary>
        public bool HasUserAccount { get; set; }

        /// <summary>Количество выговоров.</summary>
        public int ReprimandsCount { get; set; }

        /// <summary>Количество активных выговоров.</summary>
        public int ActiveReprimandsCount { get; set; }

        /// <summary>Количество завершённых обходов с отметкой о студенте.</summary>
        public int AttendanceRecordsCount { get; set; }

        /// <summary>Количество отсутствий (ABSENT).</summary>
        public int AbsencesCount { get; set; }
    }

    /// <summary>Запись истории посещаемости студента.</summary>
    public class StudentAttendanceDto
    {
        /// <summary>Идентификатор записи посещаемости.</summary>
        /// <example>10</example>
        public long RecordId { get; set; }

        /// <summary>Идентификатор обхода.</summary>
        /// <example>3</example>
        public long RoundId { get; set; }

        /// <summary>Дата и время завершения обхода (UTC, null — обход не завершён).</summary>
        public DateTime? RoundCompletedAt { get; set; }

        /// <summary>Статус посещаемости: PRESENT, ABSENT, EXCUSED.</summary>
        /// <example>ABSENT</example>
        public string Status { get; set; } = null!;

        /// <summary>Дата и время отметки (UTC).</summary>
        public DateTime RecordedAt { get; set; }
    }

    /// <summary>Параметры фильтрации истории посещаемости.</summary>
    public class StudentAttendanceQueryDto : PagedQueryDto
    {
        /// <summary>Фильтр по статусу посещаемости.</summary>
        /// <example>ABSENT</example>
        public string? Status { get; set; }

        /// <summary>Начало периода по дате отметки (включительно).</summary>
        public DateTime? From { get; set; }

        /// <summary>Конец периода по дате отметки (включительно).</summary>
        public DateTime? To { get; set; }
    }

    /// <summary>Параметры фильтрации выговоров студента.</summary>
    public class StudentReprimandsQueryDto : PagedQueryDto
    {
        /// <summary>Фильтр по статусу: ACTIVE, CANCELLED.</summary>
        /// <example>ACTIVE</example>
        public string? Status { get; set; }
    }

    /// <summary>Параметры фильтрации уведомлений студента.</summary>
    public class StudentNotificationsQueryDto : PagedQueryDto
    {
        /// <summary>Фильтр по статусу доставки: PENDING, SENT, FAILED.</summary>
        /// <example>SENT</example>
        public string? Status { get; set; }
    }

    /// <summary>Параметры фильтрации истории переселений студента.</summary>
    public class StudentAccommodationsQueryDto : PagedQueryDto
    {
    }
}
