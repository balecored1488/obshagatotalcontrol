using TotalControl.DTOs.Common;

namespace TotalControl.DTOs.Rooms
{
    /// <summary>Краткие сведения о комнате.</summary>
    public class RoomListItemDto
    {
        /// <summary>Номер комнаты.</summary>
        /// <example>101</example>
        public int RoomNumberId { get; set; }

        /// <summary>Вместимость.</summary>
        /// <example>3</example>
        public int Capacity { get; set; }

        /// <summary>Количество проживающих.</summary>
        /// <example>2</example>
        public int Occupied { get; set; }

        /// <summary>Количество свободных мест.</summary>
        /// <example>1</example>
        public int FreePlaces { get; set; }
    }

    /// <summary>Подробные сведения о комнате.</summary>
    public class RoomDetailsDto : RoomListItemDto
    {
        /// <summary>Список проживающих студентов.</summary>
        public IReadOnlyList<RoomStudentDto> Students { get; set; } = Array.Empty<RoomStudentDto>();
    }

    /// <summary>Студент, проживающий в комнате.</summary>
    public class RoomStudentDto
    {
        /// <summary>Идентификатор студента.</summary>
        /// <example>1</example>
        public long Id { get; set; }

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

        /// <summary>Дата заселения в комнату (UTC).</summary>
        public DateTime CheckDate { get; set; }
    }

    /// <summary>Информация о вместимости и заполненности комнаты.</summary>
    public class RoomOccupancyDto
    {
        /// <summary>Номер комнаты.</summary>
        /// <example>101</example>
        public int RoomNumberId { get; set; }

        /// <summary>Вместимость.</summary>
        /// <example>3</example>
        public int Capacity { get; set; }

        /// <summary>Количество проживающих.</summary>
        /// <example>2</example>
        public int Occupied { get; set; }

        /// <summary>Количество свободных мест.</summary>
        /// <example>1</example>
        public int FreePlaces { get; set; }

        /// <summary>Процент заполненности (0..100).</summary>
        /// <example>66.67</example>
        public double OccupancyPercent { get; set; }

        /// <summary>Есть ли свободные места.</summary>
        public bool HasFreePlaces { get; set; }
    }

    /// <summary>Параметры фильтрации списка комнат.</summary>
    public class RoomQueryDto : PagedQueryDto
    {
        /// <summary>Показывать только комнаты со свободными местами.</summary>
        /// <example>true</example>
        public bool? HasFreePlaces { get; set; }

        /// <summary>Фильтр по точному номеру комнаты.</summary>
        /// <example>101</example>
        public int? RoomNumber { get; set; }
    }

    /// <summary>Параметры фильтрации списка проживающих в комнате.</summary>
    public class RoomStudentsQueryDto : PagedQueryDto
    {
    }
}
