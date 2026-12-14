using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TotalControl.DTOs.AbsenceRules;
using TotalControl.DTOs.Common;
using TotalControl.Infrastructure.Security;
using TotalControl.Services;

namespace TotalControl.Controllers
{
    /// <summary>Правила отсутствия, по которым выдаются выговоры.</summary>
    [ApiController]
    [Route("api/v1/absence-rules")]
    [Produces("application/json")]
    [Authorize(Policy = AuthPolicies.Authenticated)]
    [Tags("AbsenceRules")]
    public class AbsenceRulesController : ControllerBase
    {
        private readonly IAbsenceRuleService _ruleService;

        public AbsenceRulesController(IAbsenceRuleService ruleService)
        {
            _ruleService = ruleService;
        }

        /// <summary>Список правил отсутствия.</summary>
        /// <param name="query">Фильтры по активности, поиск, пагинация.</param>
        /// <response code="200">Страница правил.</response>
        [HttpGet]
        [ProducesResponseType(typeof(PagedResponseDto<AbsenceRuleDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResponseDto<AbsenceRuleDto>>> GetAll(
            [FromQuery] AbsenceRuleQueryDto query,
            CancellationToken cancellationToken)
        {
            var result = await _ruleService.GetAsync(query, cancellationToken);
            return Ok(result);
        }

        /// <summary>Информация о правиле отсутствия.</summary>
        /// <param name="id">Идентификатор правила.</param>
        /// <response code="200">Сведения о правиле.</response>
        /// <response code="404">Правило не найдено.</response>
        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(AbsenceRuleDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<AbsenceRuleDto>> GetById(
            long id,
            CancellationToken cancellationToken)
        {
            var result = await _ruleService.GetByIdAsync(id, cancellationToken);
            return Ok(result);
        }

        /// <summary>Создание правила отсутствия.</summary>
        /// <remarks>
        /// Пример запроса:
        ///
        ///     POST /api/v1/absence-rules
        ///     {
        ///       "name": "Систематическое отсутствие",
        ///       "description": "Три и более отсутствия без уважительной причины за месяц.",
        ///       "isActive": true
        ///     }
        /// </remarks>
        /// <response code="201">Правило создано.</response>
        /// <response code="400">Некорректные параметры.</response>
        /// <response code="409">Правило с таким названием уже существует.</response>
        [HttpPost]
        [Authorize(Policy = AuthPolicies.EmployeeOnly)]
        [ProducesResponseType(typeof(AbsenceRuleDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<AbsenceRuleDto>> Create(
            [FromBody] CreateAbsenceRuleRequestDto request,
            CancellationToken cancellationToken)
        {
            var result = await _ruleService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Id },
                result);
        }

        /// <summary>Редактирование правила отсутствия.</summary>
        /// <param name="id">Идентификатор правила.</param>
        /// <param name="request">Название и описание.</param>
        /// <response code="200">Правило обновлено.</response>
        /// <response code="400">Некорректные параметры.</response>
        /// <response code="404">Правило не найдено.</response>
        /// <response code="409">Правило с таким названием уже существует.</response>
        [HttpPut("{id:long}")]
        [Authorize(Policy = AuthPolicies.EmployeeOnly)]
        [ProducesResponseType(typeof(AbsenceRuleDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<AbsenceRuleDto>> Update(
            long id,
            [FromBody] UpdateAbsenceRuleRequestDto request,
            CancellationToken cancellationToken)
        {
            var result = await _ruleService.UpdateAsync(id, request, cancellationToken);
            return Ok(result);
        }

        /// <summary>Изменение активности правила.</summary>
        /// <param name="id">Идентификатор правила.</param>
        /// <param name="request">Новое значение активности.</param>
        /// <response code="200">Активность изменена.</response>
        /// <response code="400">Не указано значение активности.</response>
        /// <response code="404">Правило не найдено.</response>
        /// <response code="409">Значение уже установлено.</response>
        [HttpPatch("{id:long}/status")]
        [Authorize(Policy = AuthPolicies.EmployeeOnly)]
        [ProducesResponseType(typeof(AbsenceRuleDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<AbsenceRuleDto>> UpdateStatus(
            long id,
            [FromBody] UpdateAbsenceRuleStatusRequestDto request,
            CancellationToken cancellationToken)
        {
            var result = await _ruleService.UpdateStatusAsync(id, request, cancellationToken);
            return Ok(result);
        }
    }
}
