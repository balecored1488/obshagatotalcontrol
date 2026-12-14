using System.ComponentModel.DataAnnotations;
using TotalControl.DTOs.Common;

namespace TotalControl.DTOs.Accommodations
{
    /// <summary>Запрос на переселение студента.</summary>
    public class CreateAccommodationRequestDto
    {
        /// <summary>Идентификатор студента.</summary>
        /// <example>1</example>
        [Required(ErrorMessage = "Идентификатор студента обязателен.")]
        [Range(1, long.MaxValue, ErrorMessage = "Идентификатор студента должен быть положительным.")]
        public long StudentId { get; set; }

        /// <summary>Номер комнаты, в которую переселяется студент.</summary>
        /// <example>102</example>
        [Required(ErrorMessage = "Номер комнаты обязателен.")]
        [Range(1, int.MaxValue, ErrorMessage = "Номер комнаты должен быть положительным.")]
        public int RoomNumberId { get; set; }

        /// <summary>Дата переселения. Если не указана — текущий момент (UTC).</summary>
        /// <example>2026-02-01T10:00:00Z</example>
        public DateTime? CheckDate { get; set; }
    }

    /// <summary>Сведения о переселении.</summary>
    public class AccommodationDto
    {
        /// <summary>Идентификатор записи.</summary>
        /// <example>1</example>
        public long Id { get; set; }

        /// <summary>Идентификатор студента.</summary>
        /// <example>1</example>
        public long StudentId { get; set; }

        /// <summary>ФИО студента.</summary>
        /// <example>Иванов Иван Иванович</example>
        public string StudentFullName { get; set; } = null!;

        /// <summary>Номер комнаты, из которой выехал студент (null — первичное заселение).</summary>
        /// <example>101</example>
        public int? RoomOutId { get; set; }

        /// <summary>Номер комнаты, в которую заселился студент.</summary>
        /// <example>102</example>
        public int RoomInId { get; set; }

        /// <summary>Дата переселения.</summary>
        public DateTime CheckDate { get; set; }

        /// <summary>Идентификатор пользователя, выполнившего переселение.</summary>
        /// <example>1</example>
        public long CreatedBy { get; set; }

        /// <summary>ФИО пользователя, выполнившего переселение.</summary>
        /// <example>Администратор общежития</example>
        public string? CreatedByName { get; set; }
    }

    /// <summary>Параметры фильтрации списка переселений.</summary>
    public class AccommodationQueryDto : PagedQueryDto
    {
        /// <summary>Фильтр по студенту.</summary>
        /// <example>1</example>
        public long? StudentId { get; set; }

        /// <summary>Фильтр по комнате заселения.</summary>
        /// <example>102</example>
        public int? RoomInId { get; set; }

        /// <summary>Начало периода по дате переселения.</summary>
        public DateTime? From { get; set; }

        /// <summary>Конец периода по дате переселения.</summary>
        public DateTime? To { get; set; }
    }
}
