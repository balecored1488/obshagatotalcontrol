using System.ComponentModel.DataAnnotations;
using TotalControl.DTOs.Common;

namespace TotalControl.DTOs.Rounds
{
    /// <summary>Запрос на создание обхода.</summary>
    public class CreateRoundRequestDto
    {
        /// <summary>
        /// Необязательная отметка для клиента. Дата начала обхода на сервере не хранится:
        /// обход фиксируется моментом создания записи, а его начало определяется по
        /// <see cref="RoundDto.CompletedAt"/> и записям посещаемости.
        /// Значение, переданное клиентом, игнорируется, автор обхода берётся из JWT.
        /// </summary>
        /// <example>2026-02-01T21:00:00Z</example>
        public DateTime? StartedAt { get; set; }
    }

    /// <summary>Сведения об обходе.</summary>
    public class RoundDto
    {
        /// <summary>Идентификатор обхода.</summary>
        /// <example>1</example>
        public long Id { get; set; }

        /// <summary>Идентификатор пользователя, проводившего обход.</summary>
        /// <example>1</example>
        public long ConductedBy { get; set; }

        /// <summary>ФИО пользователя, проводившего обход.</summary>
        /// <example>Администратор общежития</example>
        public string? ConductedByName { get; set; }

        /// <summary>Дата и время завершения обхода (UTC, null — не завершён).</summary>
        public DateTime? CompletedAt { get; set; }

        /// <summary>Признак завершённости обхода.</summary>
        public bool IsCompleted { get; set; }

        /// <summary>Количество записей посещаемости.</summary>
        /// <example>12</example>
        public int RecordsCount { get; set; }

        /// <summary>Дата и время последней отметки в обходе (UTC).</summary>
        public DateTime? LastRecordedAt { get; set; }
    }

    /// <summary>Сведения об обходе со статистикой посещаемости.</summary>
    public class RoundDetailsDto : RoundDto
    {
        /// <summary>Количество присутствующих.</summary>
        public int PresentCount { get; set; }

        /// <summary>Количество отсутствующих.</summary>
        public int AbsentCount { get; set; }

        /// <summary>Количество отсутствующих по уважительной причине.</summary>
        public int ExcusedCount { get; set; }
    }

    /// <summary>Запись посещаемости в рамках обхода.</summary>
    public class RoundRecordDto
    {
        /// <summary>Идентификатор записи.</summary>
        /// <example>1</example>
        public long Id { get; set; }

        /// <summary>Идентификатор обхода.</summary>
        /// <example>1</example>
        public long RoundId { get; set; }

        /// <summary>Идентификатор студента.</summary>
        /// <example>1</example>
        public long StudentId { get; set; }

        /// <summary>ФИО студента.</summary>
        /// <example>Иванов Иван Иванович</example>
        public string StudentFullName { get; set; } = null!;

        /// <summary>Учебная группа студента.</summary>
        /// <example>ИС-21</example>
        public string? GroupName { get; set; }

        /// <summary>Номер комнаты текущего проживания студента.</summary>
        /// <example>101</example>
        public int? RoomNumberId { get; set; }

        /// <summary>Статус посещаемости: PRESENT, ABSENT, EXCUSED.</summary>
        /// <example>ABSENT</example>
        public string Status { get; set; } = null!;

        /// <summary>Дата и время отметки (UTC).</summary>
        public DateTime RecordedAt { get; set; }
    }

    /// <summary>Запрос на добавление отметки посещаемости.</summary>
    public class CreateRoundRecordRequestDto
    {
        /// <summary>Идентификатор студента.</summary>
        /// <example>1</example>
        [Required(ErrorMessage = "Идентификатор студента обязателен.")]
        [Range(1, long.MaxValue, ErrorMessage = "Идентификатор студента должен быть положительным.")]
        public long StudentId { get; set; }

        /// <summary>Статус посещаемости: PRESENT, ABSENT, EXCUSED.</summary>
        /// <example>ABSENT</example>
        [Required(ErrorMessage = "Статус посещаемости обязателен.")]
        public string Status { get; set; } = null!;
    }

    /// <summary>Запрос на изменение отметки посещаемости.</summary>
    public class UpdateRoundRecordRequestDto
    {
        /// <summary>Новый статус посещаемости: PRESENT, ABSENT, EXCUSED.</summary>
        /// <example>EXCUSED</example>
        [Required(ErrorMessage = "Статус посещаемости обязателен.")]
        public string Status { get; set; } = null!;
    }

    /// <summary>Параметры фильтрации записей посещаемости обхода.</summary>
    public class RoundRecordQueryDto : PagedQueryDto
    {
        /// <summary>Фильтр по статусу посещаемости.</summary>
        /// <example>ABSENT</example>
        public string? Status { get; set; }

        /// <summary>Поиск по ФИО студента.</summary>
        /// <example>Иванов</example>
        public string? Search { get; set; }
    }

    /// <summary>Параметры фильтрации списка обходов.</summary>
    public class RoundQueryDto : PagedQueryDto
    {
        /// <summary>Фильтр по признаку завершённости.</summary>
        /// <example>true</example>
        public bool? IsCompleted { get; set; }

        /// <summary>Фильтр по пользователю, проводившему обход.</summary>
        public long? ConductedBy { get; set; }

        /// <summary>Начало периода по дате завершения обхода.</summary>
        public DateTime? From { get; set; }

        /// <summary>Конец периода по дате завершения обхода.</summary>
        public DateTime? To { get; set; }
    }
}
