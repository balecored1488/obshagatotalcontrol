using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TotalControl.DTOs.Accommodations;
using TotalControl.DTOs.Common;
using TotalControl.DTOs.Students;
using TotalControl.Infrastructure.Security;
using TotalControl.Services;

namespace TotalControl.Controllers
{
    /// <summary>Переселения студентов между комнатами.</summary>
    [ApiController]
    [Route("api/v1/accommodations")]
    [Produces("application/json")]
    [Authorize(Policy = AuthPolicies.Authenticated)]
    [Tags("Accommodation")]
    public class AccommodationController : ControllerBase
    {
        private readonly IAccommodationService _accommodationService;

        public AccommodationController(IAccommodationService accommodationService)
        {
            _accommodationService = accommodationService;
        }

        /// <summary>Список переселений.</summary>
        /// <param name="query">Фильтры по студенту, комнате, периоду; пагинация.</param>
        /// <response code="200">Страница переселений.</response>
        /// <response code="401">Требуется авторизация.</response>
        [HttpGet]
        [ProducesResponseType(typeof(PagedResponseDto<AccommodationDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<PagedResponseDto<AccommodationDto>>> GetAll(
            [FromQuery] AccommodationQueryDto query,
            CancellationToken cancellationToken)
        {
            var result = await _accommodationService.GetAsync(query, cancellationToken);
            return Ok(result);
        }

        /// <summary>Информация о переселении.</summary>
        /// <param name="id">Идентификатор переселения.</param>
        /// <response code="200">Сведения о переселении.</response>
        /// <response code="404">Переселение не найдено.</response>
        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(AccommodationDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<AccommodationDto>> GetById(
            long id,
            CancellationToken cancellationToken)
        {
            var result = await _accommodationService.GetByIdAsync(id, cancellationToken);
            return Ok(result);
        }

        /// <summary>Переселение студента в другую комнату.</summary>
        /// <remarks>
        /// Пример запроса:
        ///
        ///     POST /api/v1/accommodations
        ///     {
        ///       "studentId": 1,
        ///       "roomNumberId": 102,
        ///       "checkDate": "2026-02-01T10:00:00Z"
        ///     }
        ///
        /// Сервер сам определяет исходную комнату по истории переселений и берёт автора
        /// операции из JWT-токена. Переданное клиентом поле <c>createdBy</c> игнорируется.
        /// Операция выполняется в транзакции.
        /// </remarks>
        /// <response code="201">Переселение выполнено.</response>
        /// <response code="400">Некорректные параметры.</response>
        /// <response code="404">Студент или комната не найдены.</response>
        /// <response code="409">Комната заполнена, студент уже в ней или отчислен.</response>
        /// <response code="401">Требуется авторизация.</response>
        [HttpPost]
        [Authorize(Policy = AuthPolicies.EmployeeOnly)]
        [ProducesResponseType(typeof(AccommodationDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<AccommodationDto>> Create(
            [FromBody] CreateAccommodationRequestDto request,
            CancellationToken cancellationToken)
        {
            var result = await _accommodationService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Id },
                result);
        }
    }
}
