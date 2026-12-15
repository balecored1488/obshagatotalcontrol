using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TotalControl.DTOs.Common;
using TotalControl.DTOs.Sync;
using TotalControl.Infrastructure.Security;
using TotalControl.Services;

namespace TotalControl.Controllers
{
    /// <summary>Синхронизация студентов с внешней системой.</summary>
    [ApiController]
    [Route("api/v1/sync")]
    [Produces("application/json")]
    [Authorize(Policy = AuthPolicies.EmployeeOnly)]
    [Tags("Sync")]
    public class SyncController : ControllerBase
    {
        private readonly IStudentSyncService _syncService;

        public SyncController(IStudentSyncService syncService)
        {
            _syncService = syncService;
        }

        /// <summary>Запуск синхронизации студентов из внешней системы.</summary>
        /// <remarks>
        /// Выполняет полную выгрузку студентов из внешней системы, проживающих в общежитии.
        /// В локальную базу попадают только записи с <c>isStudent = true</c> и <c>livesInDormitory = true</c>;
        /// остальные пропускаются и перечисляются в деталях запуска.
        /// Клиент получает JWT внешнего API по учётной записи интеграции и кэширует его до истечения срока.
        /// Идентификация студентов выполняется по <c>ExternalStudentId</c>, дубликаты не создаются.
        /// Локальные данные о комнатах, посещаемости и выговорах не изменяются.
        /// Результат фиксируется в журнале синхронизаций.
        /// </remarks>
        /// <response code="200">Синхронизация выполнена (полностью или частично).</response>
        /// <response code="401">Требуется авторизация.</response>
        /// <response code="403">Недостаточно прав.</response>
        /// <response code="503">Внешняя система недоступна или не настроена.</response>
        [HttpPost("students")]
        [ProducesResponseType(typeof(SyncRunDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status502BadGateway)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status503ServiceUnavailable)]
        public async Task<ActionResult<SyncRunDto>> SyncStudents(CancellationToken cancellationToken)
        {
            var result = await _syncService.SyncAsync(cancellationToken);
            return Ok(result);
        }

        /// <summary>История синхронизаций.</summary>
        /// <param name="query">Фильтры по статусу и периоду, пагинация.</param>
        /// <response code="200">Страница истории синхронизаций.</response>
        [HttpGet("history")]
        [ProducesResponseType(typeof(PagedResponseDto<SyncRunDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PagedResponseDto<SyncRunDto>>> GetHistory(
            [FromQuery] SyncHistoryQueryDto query,
            CancellationToken cancellationToken)
        {
            var result = await _syncService.GetHistoryAsync(query, cancellationToken);
            return Ok(result);
        }

        /// <summary>Информация о конкретной синхронизации.</summary>
        /// <param name="id">Идентификатор записи журнала синхронизации.</param>
        /// <response code="200">Сведения о синхронизации.</response>
        /// <response code="404">Запись не найдена.</response>
        [HttpGet("history/{id:long}")]
        [ProducesResponseType(typeof(SyncRunDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<SyncRunDto>> GetById(
            long id,
            CancellationToken cancellationToken)
        {
            var result = await _syncService.GetByIdAsync(id, cancellationToken);
            return Ok(result);
        }
    }
}
