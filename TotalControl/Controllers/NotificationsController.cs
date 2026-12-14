using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TotalControl.DTOs.Common;
using TotalControl.DTOs.Notifications;
using TotalControl.Infrastructure.Security;
using TotalControl.Services;

namespace TotalControl.Controllers
{
    /// <summary>Уведомления студентам с контролем статуса доставки.</summary>
    [ApiController]
    [Route("api/v1/notifications")]
    [Produces("application/json")]
    [Authorize(Policy = AuthPolicies.Authenticated)]
    [Tags("Notifications")]
    public class NotificationsController : ControllerBase
    {
        private readonly INotificationService _notificationService;

        public NotificationsController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        /// <summary>Список уведомлений.</summary>
        /// <param name="query">Фильтры по студенту, статусу доставки, поиск, пагинация.</param>
        /// <response code="200">Страница уведомлений.</response>
        /// <response code="400">Некорректный статус.</response>
        [HttpGet]
        [ProducesResponseType(typeof(PagedResponseDto<NotificationDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PagedResponseDto<NotificationDto>>> GetAll(
            [FromQuery] NotificationQueryDto query,
            CancellationToken cancellationToken)
        {
            var result = await _notificationService.GetAsync(query, cancellationToken);
            return Ok(result);
        }

        /// <summary>Информация об уведомлении.</summary>
        /// <param name="id">Идентификатор уведомления.</param>
        /// <response code="200">Сведения об уведомлении.</response>
        /// <response code="404">Уведомление не найдено.</response>
        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(NotificationDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<NotificationDto>> GetById(
            long id,
            CancellationToken cancellationToken)
        {
            var result = await _notificationService.GetByIdAsync(id, cancellationToken);
            return Ok(result);
        }

        /// <summary>Создание и отправка уведомления.</summary>
        /// <remarks>
        /// Пример запроса:
        ///
        ///     POST /api/v1/notifications
        ///     {
        ///       "studentId": 1,
        ///       "title": "Нарушение правил проживания",
        ///       "message": "Вам выдан выговор за систематическое отсутствие."
        ///     }
        ///
        /// Адрес получателя берётся из сущности студента (<c>students.email</c>).
        /// Если адрес не заполнен или отправка не удалась, уведомление сохраняется
        /// со статусом доставки <c>FAILED</c> и может быть отправлено повторно.
        /// </remarks>
        /// <response code="201">Уведомление создано и отправлено (или зафиксирована ошибка доставки).</response>
        /// <response code="400">Некорректные параметры.</response>
        /// <response code="404">Студент не найден.</response>
        [HttpPost]
        [Authorize(Policy = AuthPolicies.EmployeeOnly)]
        [ProducesResponseType(typeof(NotificationDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<NotificationDto>> Create(
            [FromBody] CreateNotificationRequestDto request,
            CancellationToken cancellationToken)
        {
            var result = await _notificationService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Id },
                result);
        }

        /// <summary>Повторная отправка уведомления.</summary>
        /// <param name="id">Идентификатор уведомления.</param>
        /// <response code="200">Уведомление повторно обработано.</response>
        /// <response code="404">Уведомление не найдено.</response>
        /// <response code="409">Уведомление уже доставлено.</response>
        [HttpPost("{id:long}/retry")]
        [Authorize(Policy = AuthPolicies.EmployeeOnly)]
        [ProducesResponseType(typeof(NotificationDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<NotificationDto>> Retry(
            long id,
            CancellationToken cancellationToken)
        {
            var result = await _notificationService.RetryAsync(id, cancellationToken);
            return Ok(result);
        }
    }
}
