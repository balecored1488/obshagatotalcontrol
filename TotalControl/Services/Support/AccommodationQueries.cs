using Microsoft.EntityFrameworkCore;
using TotalControl.Context;

namespace TotalControl.Services.Support
{
    /// <summary>
    /// Запросы, связанные с размещением студентов.
    /// Текущая комната студента определяется последней записью переселения,
    /// так как номер комнаты не хранится в сущности студента.
    /// </summary>
    public static class AccommodationQueries
    {
        /// <summary>Текущее размещение: студент и комната его последнего переселения.</summary>
        public sealed class CurrentPlacement
        {
            public long StudentId { get; set; }
            public int RoomInId { get; set; }
            public DateTime CheckDate { get; set; }
        }

        /// <summary>
        /// Возвращает последнее переселение каждого студента.
        /// Выполняется на стороне БД через анти-join без загрузки всех записей в память.
        /// </summary>
        public static IQueryable<CurrentPlacement> CurrentPlacements(ApiContext context) =>
            context.Accommodations
                .AsNoTracking()
                .Where(a => !context.Accommodations.Any(b =>
                    b.StudentId == a.StudentId &&
                    (b.CheckDate > a.CheckDate || (b.CheckDate == a.CheckDate && b.Id > a.Id))))
                .Select(a => new CurrentPlacement
                {
                    StudentId = a.StudentId,
                    RoomInId = a.RoomInId,
                    CheckDate = a.CheckDate
                });
    }
}
