using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TotalControl.DTOs.Common;
using TotalControl.DTOs.Rounds;
using TotalControl.Infrastructure.Security;
using TotalControl.Services;

namespace TotalControl.Controllers
{
    /// <summary>Обходы общежития и отметки посещаемости.</summary>
    [ApiController]
    [Route("api/v1/rounds")]
    [Produces("application/json")]
    [Authorize(Policy = AuthPolicies.Authenticated)]
    [Tags("Rounds")]
    public class RoundsController : ControllerBase
    {
        private readonly IRoundService _roundService;

        public RoundsController(IRoundService roundService)
        {
            _roundService = roundService;
        }

        /// <summary>Список обходов.</summary>
        /// <param name="query">Фильтры по завершённости, автору, периоду; пагинация.</param>
        /// <response code="200">Страница обходов.</response>
        /// <response code="401">Требуется авторизация.</response>
        [HttpGet]
        [ProducesResponseType(typeof(PagedResponseDto<RoundDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<PagedResponseDto<RoundDto>>> GetAll(
            [FromQuery] RoundQueryDto query,
            CancellationToken cancellationToken)
        {
            var result = await _roundService.GetAsync(query, cancellationToken);
            return Ok(result);
        }

        /// <summary>Информация об обходе со статистикой посещаемости.</summary>
        /// <param name="id">Идентификатор обхода.</param>
        /// <response code="200">Сведения об обходе.</response>
        /// <response code="404">Обход не найден.</response>
        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(RoundDetailsDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<RoundDetailsDto>> GetById(
            long id,
            CancellationToken cancellationToken)
        {
            var result = await _roundService.GetByIdAsync(id, cancellationToken);
            return Ok(result);
        }

        /// <summary>Создание обхода.</summary>
        /// <remarks>
        /// Автор обхода берётся из JWT-токена. Тело запроса необязательно.
        /// </remarks>
        /// <response code="201">Обход создан.</response>
        /// <response code="401">Требуется авторизация.</response>
        /// <response code="403">Недостаточно прав.</response>
        [HttpPost]
        [Authorize(Policy = AuthPolicies.EmployeeOnly)]
        [ProducesResponseType(typeof(RoundDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<RoundDto>> Create(
            [FromBody] CreateRoundRequestDto? request,
            CancellationToken cancellationToken)
        {
            var result = await _roundService.CreateAsync(request ?? new CreateRoundRequestDto(), cancellationToken);
            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Id },
                result);
        }

        /// <summary>Записи посещаемости обхода.</summary>
        /// <param name="id">Идентификатор обхода.</param>
        /// <param name="query">Фильтры по статусу, поиску, пагинация.</param>
        /// <response code="200">Страница записей.</response>
        /// <response code="404">Обход не найден.</response>
        [HttpGet("{id:long}/records")]
        [ProducesResponseType(typeof(PagedResponseDto<RoundRecordDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<PagedResponseDto<RoundRecordDto>>> GetRecords(
            long id,
            [FromQuery] RoundRecordQueryDto query,
            CancellationToken cancellationToken)
        {
            var result = await _roundService.GetRecordsAsync(id, query, cancellationToken);
            return Ok(result);
        }

        /// <summary>Добавление отметки посещаемости.</summary>
        /// <remarks>
        /// Пример запроса:
        ///
        ///     POST /api/v1/rounds/1/records
        ///     {
        ///       "studentId": 1,
        ///       "status": "ABSENT"
        ///     }
        ///
        /// Допустимые значения <c>status</c>: PRESENT, ABSENT, EXCUSED.
        /// Повторная отметка того же студента в одном обходе возвращает 409.
        /// </remarks>
        /// <param name="id">Идентификатор обхода.</param>
        /// <param name="request">Студент и статус посещаемости.</param>
        /// <response code="201">Отметка добавлена.</response>
        /// <response code="400">Некорректный статус.</response>
        /// <response code="404">Обход или студент не найдены.</response>
        /// <response code="409">Обход завершён или отметка уже существует.</response>
        [HttpPost("{id:long}/records")]
        [Authorize(Policy = AuthPolicies.EmployeeOnly)]
        [ProducesResponseType(typeof(RoundRecordDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<RoundRecordDto>> AddRecord(
            long id,
            [FromBody] CreateRoundRecordRequestDto request,
            CancellationToken cancellationToken)
        {
            var result = await _roundService.AddRecordAsync(id, request, cancellationToken);
            return CreatedAtAction(
                nameof(GetRecords),
                new { id },
                result);
        }

        /// <summary>Изменение отметки посещаемости.</summary>
        /// <param name="id">Идентификатор обхода.</param>
        /// <param name="recordId">Идентификатор отметки.</param>
        /// <param name="request">Новый статус посещаемости.</param>
        /// <response code="200">Отметка изменена.</response>
        /// <response code="400">Некорректный статус.</response>
        /// <response code="404">Обход или отметка не найдены.</response>
        /// <response code="409">Обход завершён.</response>
        [HttpPut("{id:long}/records/{recordId:long}")]
        [Authorize(Policy = AuthPolicies.EmployeeOnly)]
        [ProducesResponseType(typeof(RoundRecordDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<RoundRecordDto>> UpdateRecord(
            long id,
            long recordId,
            [FromBody] UpdateRoundRecordRequestDto request,
            CancellationToken cancellationToken)
        {
            var result = await _roundService.UpdateRecordAsync(id, recordId, request, cancellationToken);
            return Ok(result);
        }

        /// <summary>Завершение обхода.</summary>
        /// <response code="200">Обход завершён.</response>
        /// <response code="404">Обход не найден.</response>
        /// <response code="409">Обход уже завершён или не содержит отметок.</response>
        [HttpPost("{id:long}/complete")]
        [Authorize(Policy = AuthPolicies.EmployeeOnly)]
        [ProducesResponseType(typeof(RoundDetailsDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<RoundDetailsDto>> Complete(
            long id,
            CancellationToken cancellationToken)
        {
            var result = await _roundService.CompleteAsync(id, cancellationToken);
            return Ok(result);
        }
    }
}
