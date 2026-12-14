using System.ComponentModel.DataAnnotations;
using TotalControl.DTOs.Common;

namespace TotalControl.DTOs.Reprimands
{
    /// <summary>Запрос на выдачу выговора.</summary>
    public class CreateReprimandRequestDto
    {
        /// <summary>Идентификатор студента.</summary>
        /// <example>1</example>
        [Required(ErrorMessage = "Идентификатор студента обязателен.")]
        [Range(1, long.MaxValue, ErrorMessage = "Идентификатор студента должен быть положительным.")]
        public long StudentId { get; set; }

        /// <summary>Идентификатор правила отсутствия, по которому выдаётся выговор.</summary>
        /// <example>1</example>
        [Required(ErrorMessage = "Идентификатор правила обязателен.")]
        [Range(1, long.MaxValue, ErrorMessage = "Идентификатор правила должен быть положительным.")]
        public long RuleId { get; set; }
    }

    /// <summary>Сведения о выговоре.</summary>
    public class ReprimandDto
    {
        /// <summary>Идентификатор выговора.</summary>
        /// <example>1</example>
        public long Id { get; set; }

        /// <summary>Идентификатор студента.</summary>
        /// <example>1</example>
        public long StudentId { get; set; }

        /// <summary>ФИО студента.</summary>
        /// <example>Иванов Иван Иванович</example>
        public string StudentFullName { get; set; } = null!;

        /// <summary>Идентификатор правила.</summary>
        /// <example>1</example>
        public long RuleId { get; set; }

        /// <summary>Название правила.</summary>
        /// <example>Систематическое отсутствие</example>
        public string RuleName { get; set; } = null!;

        /// <summary>Дата и время выдачи (UTC).</summary>
        public DateTime IssuedAt { get; set; }

        /// <summary>Идентификатор автора выдачи.</summary>
        public long IssuedBy { get; set; }

        /// <summary>ФИО автора выдачи.</summary>
        public string? IssuedByName { get; set; }

        /// <summary>Статус: ACTIVE или CANCELLED.</summary>
        /// <example>ACTIVE</example>
        public string Status { get; set; } = null!;

        /// <summary>Идентификатор автора отмены.</summary>
        public long? CancelledBy { get; set; }

        /// <summary>ФИО автора отмены.</summary>
        public string? CancelledByName { get; set; }

        /// <summary>Дата и время отмены (UTC).</summary>
        public DateTime? CancelledAt { get; set; }
    }

    /// <summary>Параметры фильтрации списка выговоров.</summary>
    public class ReprimandQueryDto : PagedQueryDto
    {
        /// <summary>Фильтр по студенту.</summary>
        /// <example>1</example>
        public long? StudentId { get; set; }

        /// <summary>Фильтр по правилу.</summary>
        /// <example>1</example>
        public long? RuleId { get; set; }

        /// <summary>Фильтр по статусу: ACTIVE, CANCELLED.</summary>
        /// <example>ACTIVE</example>
        public string? Status { get; set; }

        /// <summary>Начало периода по дате выдачи.</summary>
        public DateTime? From { get; set; }

        /// <summary>Конец периода по дате выдачи.</summary>
        public DateTime? To { get; set; }
    }
}

namespace TotalControl.DTOs.AbsenceRules
{
    /// <summary>Запрос на создание правила отсутствия.</summary>
    public class CreateAbsenceRuleRequestDto
    {
        /// <summary>Название правила.</summary>
        /// <example>Систематическое отсутствие</example>
        [Required(ErrorMessage = "Название правила обязательно.")]
        [StringLength(150, MinimumLength = 3, ErrorMessage = "Название должно содержать от 3 до 150 символов.")]
        public string Name { get; set; } = null!;

        /// <summary>Описание правила.</summary>
        /// <example>Три и более отсутствия без уважительной причины за месяц.</example>
        [StringLength(2000, ErrorMessage = "Описание не должно превышать 2000 символов.")]
        public string? Description { get; set; }

        /// <summary>Признак активности правила.</summary>
        /// <example>true</example>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>Запрос на редактирование правила отсутствия.</summary>
    public class UpdateAbsenceRuleRequestDto
    {
        /// <summary>Название правила.</summary>
        /// <example>Систематическое отсутствие</example>
        [Required(ErrorMessage = "Название правила обязательно.")]
        [StringLength(150, MinimumLength = 3, ErrorMessage = "Название должно содержать от 3 до 150 символов.")]
        public string Name { get; set; } = null!;

        /// <summary>Описание правила.</summary>
        [StringLength(2000, ErrorMessage = "Описание не должно превышать 2000 символов.")]
        public string? Description { get; set; }
    }

    /// <summary>Запрос на изменение активности правила.</summary>
    public class UpdateAbsenceRuleStatusRequestDto
    {
        /// <summary>Новое значение признака активности.</summary>
        /// <example>false</example>
        [Required(ErrorMessage = "Признак активности обязателен.")]
        public bool? IsActive { get; set; }
    }

    /// <summary>Сведения о правиле отсутствия.</summary>
    public class AbsenceRuleDto
    {
        /// <summary>Идентификатор правила.</summary>
        /// <example>1</example>
        public long Id { get; set; }

        /// <summary>Название.</summary>
        /// <example>Систематическое отсутствие</example>
        public string Name { get; set; } = null!;

        /// <summary>Описание.</summary>
        public string? Description { get; set; }

        /// <summary>Признак активности.</summary>
        public bool IsActive { get; set; }

        /// <summary>Идентификатор автора создания.</summary>
        public long CreatedBy { get; set; }

        /// <summary>ФИО автора создания.</summary>
        public string? CreatedByName { get; set; }

        /// <summary>Дата создания (UTC).</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Дата последнего изменения (UTC).</summary>
        public DateTime UpdatedAt { get; set; }

        /// <summary>Количество выговоров, выданных по правилу.</summary>
        public int ReprimandsCount { get; set; }
    }

    /// <summary>Параметры фильтрации списка правил.</summary>
    public class AbsenceRuleQueryDto : PagedQueryDto
    {
        /// <summary>Фильтр по активности.</summary>
        /// <example>true</example>
        public bool? IsActive { get; set; }

        /// <summary>Поиск по названию или описанию.</summary>
        /// <example>отсутствие</example>
        public string? Search { get; set; }
    }
}
