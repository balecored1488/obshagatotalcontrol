using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TotalControl.DTOs.Common;
using TotalControl.DTOs.Accommodations;
using TotalControl.DTOs.Notifications;
using TotalControl.DTOs.Reprimands;
using TotalControl.DTOs.Students;
using TotalControl.Infrastructure.Security;
using TotalControl.Services;

namespace TotalControl.Controllers
{
    /// <summary>
    /// Просмотр студентов, полученных из внешней системы, а также их посещаемости,
    /// выговоров и уведомлений. Создание, изменение и удаление студентов не поддерживается:
    /// источник данных — внешний REST API.
    /// </summary>
    [ApiController]
    [Route("api/v1/students")]
    [Produces("application/json")]
    [Authorize(Policy = AuthPolicies.Authenticated)]
    [Tags("Students")]
    public class StudentsController : ControllerBase
    {
        private readonly IStudentService _studentService;
        private readonly IAccommodationService _accommodationService;

        public StudentsController(IStudentService studentService, IAccommodationService accommodationService)
        {
            _studentService = studentService;
            _accommodationService = accommodationService;
        }

        /// <summary>Список студентов с пагинацией и фильтрацией.</summary>
        /// <param name="query">Фильтры: номер комнаты, учебная группа, статус, поиск, пагинация.</param>
        /// <response code="200">Страница студентов.</response>
        /// <response code="400">Некорректные параметры фильтрации.</response>
        /// <response code="401">Требуется авторизация.</response>
        [HttpGet]
        [ProducesResponseType(typeof(PagedResponseDto<StudentListItemDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<PagedResponseDto<StudentListItemDto>>> GetAll(
            [FromQuery] StudentQueryDto query,
            CancellationToken cancellationToken)
        {
            var result = await _studentService.GetStudentsAsync(query, cancellationToken);
            return Ok(result);
        }

        /// <summary>Список студентов, проживающих в общежитии в данный момент.</summary>
        /// <remarks>
        /// Возвращает всех студентов с действующим размещением, без фильтров и пагинации.
        /// Номер комнаты берётся из последней записи переселения: внешний API сведений о комнатах не содержит.
        /// Студенты без размещения в ответ не попадают.
        /// </remarks>
        /// <response code="200">Все проживающие студенты.</response>
        /// <response code="401">Требуется авторизация.</response>
        [HttpGet("residents")]
        [ProducesResponseType(typeof(IReadOnlyList<StudentListItemDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<IReadOnlyList<StudentListItemDto>>> GetResidents(
            CancellationToken cancellationToken)
        {
            var result = await _studentService.GetResidentsAsync(cancellationToken);
            return Ok(result);
        }

        /// <summary>Информация о студенте.</summary>
        /// <param name="id">Идентификатор студента.</param>
        /// <response code="200">Сведения о студенте.</response>
        /// <response code="404">Студент не найден.</response>
        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(StudentDetailsDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<StudentDetailsDto>> GetById(
            long id,
            CancellationToken cancellationToken)
        {
            var result = await _studentService.GetByIdAsync(id, cancellationToken);
            return Ok(result);
        }

        /// <summary>История посещаемости студента.</summary>
        /// <param name="id">Идентификатор студента.</param>
        /// <param name="query">Фильтры по статусу и периоду, пагинация.</param>
        /// <response code="200">Страница записей посещаемости.</response>
        /// <response code="404">Студент не найден.</response>
        [HttpGet("{id:long}/attendance")]
        [ProducesResponseType(typeof(PagedResponseDto<StudentAttendanceDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<PagedResponseDto<StudentAttendanceDto>>> GetAttendance(
            long id,
            [FromQuery] StudentAttendanceQueryDto query,
            CancellationToken cancellationToken)
        {
            var result = await _studentService.GetAttendanceAsync(id, query, cancellationToken);
            return Ok(result);
        }

        /// <summary>Выговоры студента.</summary>
        /// <param name="id">Идентификатор студента.</param>
        /// <param name="query">Фильтр по статусу и пагинация.</param>
        /// <response code="200">Страница выговоров.</response>
        /// <response code="404">Студент не найден.</response>
        [HttpGet("{id:long}/reprimands")]
        [ProducesResponseType(typeof(PagedResponseDto<ReprimandDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<PagedResponseDto<ReprimandDto>>> GetReprimands(
            long id,
            [FromQuery] StudentReprimandsQueryDto query,
            CancellationToken cancellationToken)
        {
            var result = await _studentService.GetReprimandsAsync(id, query, cancellationToken);
            return Ok(result);
        }

        /// <summary>Уведомления студента.</summary>
        /// <param name="id">Идентификатор студента.</param>
        /// <param name="query">Фильтр по статусу доставки и пагинация.</param>
        /// <response code="200">Страница уведомлений.</response>
        /// <response code="404">Студент не найден.</response>
        [HttpGet("{id:long}/notifications")]
        [ProducesResponseType(typeof(PagedResponseDto<NotificationDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<PagedResponseDto<NotificationDto>>> GetNotifications(
            long id,
            [FromQuery] StudentNotificationsQueryDto query,
            CancellationToken cancellationToken)
        {
            var result = await _studentService.GetNotificationsAsync(id, query, cancellationToken);
            return Ok(result);
        }

        /// <summary>История переселений студента.</summary>
        /// <param name="id">Идентификатор студента.</param>
        /// <param name="query">Пагинация.</param>
        /// <response code="200">Страница переселений.</response>
        /// <response code="404">Студент не найден.</response>
        [HttpGet("{id:long}/accommodations")]
        [ProducesResponseType(typeof(PagedResponseDto<DTOs.Accommodations.AccommodationDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<PagedResponseDto<DTOs.Accommodations.AccommodationDto>>> GetAccommodations(
            long id,
            [FromQuery] StudentAccommodationsQueryDto query,
            CancellationToken cancellationToken)
        {
            var result = await _accommodationService.GetByStudentAsync(id, query, cancellationToken);

            return Ok(result);
        }
    }
}
