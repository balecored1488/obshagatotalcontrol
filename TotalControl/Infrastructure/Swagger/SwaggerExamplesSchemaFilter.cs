using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using TotalControl.DTOs.AbsenceRules;
using TotalControl.DTOs.Accommodations;
using TotalControl.DTOs.Audit;
using TotalControl.DTOs.Auth;
using TotalControl.DTOs.Notifications;
using TotalControl.DTOs.Reprimands;
using TotalControl.DTOs.Rooms;
using TotalControl.DTOs.Rounds;
using TotalControl.DTOs.Students;
using TotalControl.DTOs.Sync;

namespace TotalControl.Infrastructure.Swagger
{
    /// <summary>
    /// Добавляет примеры значений к схемам DTO, чтобы Swagger UI показывал
    /// реалистичные тела запросов и ответов.
    /// </summary>
    public class SwaggerExamplesSchemaFilter : ISchemaFilter
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private static readonly Dictionary<Type, object> Examples = new()
        {
            [typeof(LoginRequestDto)] = new LoginRequestDto { Login = "employee", Password = "Employee#2026" },
            [typeof(LoginResponseDto)] = new LoginResponseDto
            {
                AccessToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.example",
                TokenType = "Bearer",
                ExpiresAt = new DateTime(2026, 12, 14, 20, 0, 0, DateTimeKind.Utc),
                User = new CurrentUserDto
                {
                    Id = 1, Login = "employee", Role = "EMPLOYEE", IsActive = true,
                    FullName = "Администратор общежития", EmployeeId = 1
                }
            },
            [typeof(CurrentUserDto)] = new CurrentUserDto
            {
                Id = 1, Login = "employee", Role = "EMPLOYEE", IsActive = true,
                FullName = "Администратор общежития", EmployeeId = 1
            },
            [typeof(LogoutResponseDto)] = new LogoutResponseDto
            {
                Message = "Сессия завершена.", LoggedOutAt = new DateTime(2026, 12, 14, 20, 0, 0, DateTimeKind.Utc)
            },
            [typeof(StudentListItemDto)] = new StudentListItemDto
            {
                Id = 1, ExternalStudentId = "152", FullName = "Иванов Иван Иванович",
                GroupName = "ИС-21", Email = "ivanov@example.com", Status = "ACTIVE",
                CurrentRoomNumberId = 101, CurrentRoomCheckDate = new DateTime(2026, 2, 1)
            },
            [typeof(StudentAttendanceDto)] = new StudentAttendanceDto
            {
                RecordId = 10, RoundId = 3, RoundCompletedAt = new DateTime(2026, 2, 1, 21, 30, 0, DateTimeKind.Utc),
                Status = "ABSENT", RecordedAt = new DateTime(2026, 2, 1, 21, 10, 0, DateTimeKind.Utc)
            },
            [typeof(RoomListItemDto)] = new RoomListItemDto
            {
                RoomNumberId = 101, Capacity = 3, Occupied = 2, FreePlaces = 1
            },
            [typeof(RoomOccupancyDto)] = new RoomOccupancyDto
            {
                RoomNumberId = 101, Capacity = 3, Occupied = 2, FreePlaces = 1,
                OccupancyPercent = 66.67, HasFreePlaces = true
            },
            [typeof(RoomStudentDto)] = new RoomStudentDto
            {
                Id = 1, FullName = "Иванов Иван Иванович", GroupName = "ИС-21",
                Email = "ivanov@example.com", Status = "ACTIVE", CheckDate = new DateTime(2026, 2, 1)
            },
            [typeof(CreateAccommodationRequestDto)] = new CreateAccommodationRequestDto
            {
                StudentId = 1, RoomNumberId = 102, CheckDate = new DateTime(2026, 2, 1, 10, 0, 0, DateTimeKind.Utc)
            },
            [typeof(AccommodationDto)] = new AccommodationDto
            {
                Id = 1, StudentId = 1, StudentFullName = "Иванов Иван Иванович",
                RoomOutId = 101, RoomInId = 102, CheckDate = new DateTime(2026, 2, 1),
                CreatedBy = 1, CreatedByName = "Администратор общежития"
            },
            [typeof(CreateRoundRequestDto)] = new CreateRoundRequestDto(),
            [typeof(RoundDto)] = new RoundDto
            {
                Id = 1, ConductedBy = 1, ConductedByName = "Администратор общежития",
                CompletedAt = null, IsCompleted = false, RecordsCount = 12,
                LastRecordedAt = new DateTime(2026, 2, 1, 21, 15, 0, DateTimeKind.Utc)
            },
            [typeof(CreateRoundRecordRequestDto)] = new CreateRoundRecordRequestDto
            {
                StudentId = 1, Status = "ABSENT"
            },
            [typeof(UpdateRoundRecordRequestDto)] = new UpdateRoundRecordRequestDto { Status = "EXCUSED" },
            [typeof(RoundRecordDto)] = new RoundRecordDto
            {
                Id = 1, RoundId = 1, StudentId = 1, StudentFullName = "Иванов Иван Иванович",
                GroupName = "ИС-21", RoomNumberId = 101, Status = "ABSENT",
                RecordedAt = new DateTime(2026, 2, 1, 21, 10, 0, DateTimeKind.Utc)
            },
            [typeof(CreateReprimandRequestDto)] = new CreateReprimandRequestDto { StudentId = 1, RuleId = 1 },
            [typeof(ReprimandDto)] = new ReprimandDto
            {
                Id = 1, StudentId = 1, StudentFullName = "Иванов Иван Иванович",
                RuleId = 1, RuleName = "Систематическое отсутствие",
                IssuedAt = new DateTime(2026, 2, 1, 22, 0, 0, DateTimeKind.Utc),
                IssuedBy = 1, IssuedByName = "Администратор общежития", Status = "ACTIVE"
            },
            [typeof(CreateAbsenceRuleRequestDto)] = new CreateAbsenceRuleRequestDto
            {
                Name = "Систематическое отсутствие",
                Description = "Три и более отсутствия без уважительной причины за месяц.",
                IsActive = true
            },
            [typeof(UpdateAbsenceRuleRequestDto)] = new UpdateAbsenceRuleRequestDto
            {
                Name = "Систематическое отсутствие",
                Description = "Три и более отсутствия без уважительной причины за месяц."
            },
            [typeof(UpdateAbsenceRuleStatusRequestDto)] = new UpdateAbsenceRuleStatusRequestDto { IsActive = false },
            [typeof(AbsenceRuleDto)] = new AbsenceRuleDto
            {
                Id = 1, Name = "Систематическое отсутствие",
                Description = "Три и более отсутствия без уважительной причины за месяц.",
                IsActive = true, CreatedBy = 1, CreatedByName = "Администратор общежития",
                CreatedAt = new DateTime(2026, 2, 1, 20, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 2, 1, 20, 0, 0, DateTimeKind.Utc),
                ReprimandsCount = 1
            },
            [typeof(CreateNotificationRequestDto)] = new CreateNotificationRequestDto
            {
                StudentId = 1, Title = "Нарушение правил проживания",
                Message = "Вам выдан выговор за систематическое отсутствие."
            },
            [typeof(NotificationDto)] = new NotificationDto
            {
                Id = 1, StudentId = 1, StudentFullName = "Иванов Иван Иванович",
                StudentEmail = "ivanov@example.com", Title = "Нарушение правил проживания",
                Message = "Вам выдан выговор за систематическое отсутствие.",
                CreatedAt = new DateTime(2026, 2, 1, 22, 5, 0, DateTimeKind.Utc), DeliveryStatus = "SENT"
            },
            [typeof(SyncRunDto)] = new SyncRunDto
            {
                Id = 1, StartedAt = new DateTime(2026, 2, 1, 6, 0, 0, DateTimeKind.Utc),
                CompletedAt = new DateTime(2026, 2, 1, 6, 0, 12, DateTimeKind.Utc),
                ImportedCount = 12, UpdatedCount = 5, ErrorCount = 0, Status = "SUCCESS",
                Details = "Получено из внешней системы: 17; страниц: 1; добавлено: 12; обновлено: 5; пропущено: 0; ошибок: 0."
            },
            [typeof(AuditLogDto)] = new AuditLogDto
            {
                Id = 1, UserId = 1, UserLogin = "employee", Action = "ROUND_CREATED",
                EntityType = "Round", EntityId = 1, Details = "{\"ConductedBy\":1}",
                CreatedAt = new DateTime(2026, 2, 1, 21, 0, 0, DateTimeKind.Utc)
            },
            [typeof(DTOs.Common.ErrorResponseDto)] = new DTOs.Common.ErrorResponseDto
            {
                Success = false, StatusCode = 404, Error = "not_found",
                Message = "Студент с идентификатором 42 не найден.", TraceId = "0HNQPRND2SE7E:00000001"
            }
        };

        public void Apply(IOpenApiSchema schema, SchemaFilterContext context)
        {
            if (schema is not OpenApiSchema concrete || !Examples.TryGetValue(context.Type, out var example))
            {
                return;
            }

            concrete.Examples = new List<JsonNode>
            {
                JsonSerializer.SerializeToNode(example, context.Type, JsonOptions)!
            };
        }
    }
}
