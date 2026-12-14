using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TotalControl.DTOs.Common;
using TotalControl.DTOs.Reprimands;
using TotalControl.Infrastructure.Security;
using TotalControl.Services;

namespace TotalControl.Controllers
{
    /// <summary>Выговоры студентам.</summary>
    [ApiController]
    [Route("api/v1/reprimands")]
    [Produces("application/json")]
    [Authorize(Policy = AuthPolicies.Authenticated)]
    [Tags("Reprimands")]
    public class ReprimandsController : ControllerBase
    {
        private readonly IReprimandService _reprimandService;

        public ReprimandsController(IReprimandService reprimandService)
        {
            _reprimandService = reprimandService;
        }

        /// <summary>Список выговоров.</summary>
        /// <param name="query">Фильтры по студенту, правилу, статусу, периоду; пагинация.</param>
        /// <response code="200">Страница выговоров.</response>
        /// <response code="400">Некорректный статус.</response>
        [HttpGet]
        [ProducesResponseType(typeof(PagedResponseDto<ReprimandDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PagedResponseDto<ReprimandDto>>> GetAll(
            [FromQuery] ReprimandQueryDto query,
            CancellationToken cancellationToken)
        {
            var result = await _reprimandService.GetAsync(query, cancellationToken);
            return Ok(result);
        }

        /// <summary>Информация о выговоре.</summary>
        /// <param name="id">Идентификатор выговора.</param>
        /// <response code="200">Сведения о выговоре.</response>
        /// <response code="404">Выговор не найден.</response>
        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(ReprimandDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ReprimandDto>> GetById(
            long id,
            CancellationToken cancellationToken)
        {
            var result = await _reprimandService.GetByIdAsync(id, cancellationToken);
            return Ok(result);
        }

        /// <summary>Выдача выговора студенту.</summary>
        /// <remarks>
        /// Пример запроса:
        ///
        ///     POST /api/v1/reprimands
        ///     {
        ///       "studentId": 1,
        ///       "ruleId": 1
        ///     }
        ///
        /// Автор выдачи берётся из JWT-токена, дата выдачи — текущий момент.
        /// </remarks>
        /// <response code="201">Выговор выдан.</response>
        /// <response code="400">Некорректные параметры.</response>
        /// <response code="404">Студент или правило не найдены.</response>
        /// <response code="409">Правило неактивно.</response>
        [HttpPost]
        [Authorize(Policy = AuthPolicies.EmployeeOnly)]
        [ProducesResponseType(typeof(ReprimandDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<ReprimandDto>> Create(
            [FromBody] CreateReprimandRequestDto request,
            CancellationToken cancellationToken)
        {
            var result = await _reprimandService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Id },
                result);
        }

        /// <summary>Отмена выговора.</summary>
        /// <remarks>Автор отмены берётся из JWT-токена, дата отмены — текущий момент.</remarks>
        /// <param name="id">Идентификатор выговора.</param>
        /// <response code="200">Выговор отменён.</response>
        /// <response code="404">Выговор не найден.</response>
        /// <response code="409">Выговор уже отменён.</response>
        [HttpPost("{id:long}/cancel")]
        [Authorize(Policy = AuthPolicies.EmployeeOnly)]
        [ProducesResponseType(typeof(ReprimandDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<ReprimandDto>> Cancel(
            long id,
            CancellationToken cancellationToken)
        {
            var result = await _reprimandService.CancelAsync(id, cancellationToken);
            return Ok(result);
        }
    }
}
