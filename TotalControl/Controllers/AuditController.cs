using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TotalControl.DTOs.Audit;
using TotalControl.DTOs.Common;
using TotalControl.Infrastructure.Security;
using TotalControl.Services;

namespace TotalControl.Controllers
{
    /// <summary>
    /// Журнал аудита: только чтение. Изменение и удаление записей через API не предусмотрены.
    /// Доступен исключительно сотрудникам.
    /// </summary>
    [ApiController]
    [Route("api/v1/audit")]
    [Produces("application/json")]
    [Authorize(Policy = AuthPolicies.EmployeeOnly)]
    [Tags("Audit")]
    public class AuditController : ControllerBase
    {
        private readonly IAuditService _auditService;

        public AuditController(IAuditService auditService)
        {
            _auditService = auditService;
        }

        /// <summary>Список записей аудита.</summary>
        /// <param name="query">Фильтры по пользователю, действию, сущности, периоду; пагинация.</param>
        /// <response code="200">Страница записей аудита.</response>
        /// <response code="401">Требуется авторизация.</response>
        /// <response code="403">Недостаточно прав.</response>
        [HttpGet]
        [ProducesResponseType(typeof(PagedResponseDto<AuditLogDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<PagedResponseDto<AuditLogDto>>> GetAll(
            [FromQuery] AuditQueryDto query,
            CancellationToken cancellationToken)
        {
            var result = await _auditService.GetAsync(query, cancellationToken);
            return Ok(result);
        }

        /// <summary>Информация о конкретной записи аудита.</summary>
        /// <param name="id">Идентификатор записи.</param>
        /// <response code="200">Сведения о записи аудита.</response>
        /// <response code="404">Запись не найдена.</response>
        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(AuditLogDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<AuditLogDto>> GetById(
            long id,
            CancellationToken cancellationToken)
        {
            var result = await _auditService.GetByIdAsync(id, cancellationToken);
            return Ok(result);
        }
    }
}
