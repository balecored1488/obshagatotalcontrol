using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TotalControl.DTOs.Common;
using TotalControl.DTOs.Rooms;
using TotalControl.Infrastructure.Security;
using TotalControl.Services;

namespace TotalControl.Controllers
{
    /// <summary>Комнаты общежития: просмотр, создание, изменение вместимости и удаление.</summary>
    [ApiController]
    [Route("api/v1/rooms")]
    [Produces("application/json")]
    [Authorize(Policy = AuthPolicies.Authenticated)]
    [Tags("Rooms")]
    public class RoomsController : ControllerBase
    {
        private readonly IRoomService _roomService;

        public RoomsController(IRoomService roomService)
        {
            _roomService = roomService;
        }

        /// <summary>Список комнат с числом проживающих.</summary>
        /// <param name="query">Фильтры по номеру, наличию свободных мест, пагинация.</param>
        /// <response code="200">Страница комнат.</response>
        /// <response code="401">Требуется авторизация.</response>
        [HttpGet]
        [ProducesResponseType(typeof(PagedResponseDto<RoomListItemDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<PagedResponseDto<RoomListItemDto>>> GetAll(
            [FromQuery] RoomQueryDto query,
            CancellationToken cancellationToken)
        {
            var result = await _roomService.GetRoomsAsync(query, cancellationToken);
            return Ok(result);
        }

        /// <summary>Информация о комнате, включая проживающих студентов.</summary>
        /// <param name="id">Номер комнаты.</param>
        /// <response code="200">Сведения о комнате.</response>
        /// <response code="404">Комната не найдена.</response>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(RoomDetailsDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<RoomDetailsDto>> GetById(
            int id,
            CancellationToken cancellationToken)
        {
            var result = await _roomService.GetByIdAsync(id, cancellationToken);
            return Ok(result);
        }

        /// <summary>Список проживающих в комнате студентов.</summary>
        /// <param name="id">Номер комнаты.</param>
        /// <param name="query">Пагинация.</param>
        /// <response code="200">Страница проживающих студентов.</response>
        /// <response code="404">Комната не найдена.</response>
        [HttpGet("{id:int}/students")]
        [ProducesResponseType(typeof(PagedResponseDto<RoomStudentDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<PagedResponseDto<RoomStudentDto>>> GetStudents(
            int id,
            [FromQuery] RoomStudentsQueryDto query,
            CancellationToken cancellationToken)
        {
            var result = await _roomService.GetStudentsAsync(id, query, cancellationToken);
            return Ok(result);
        }

        /// <summary>Вместимость и заполненность комнаты.</summary>
        /// <param name="id">Номер комнаты.</param>
        /// <response code="200">Сведения о вместимости.</response>
        /// <response code="404">Комната не найдена.</response>
        [HttpGet("{id:int}/occupancy")]
        [ProducesResponseType(typeof(RoomOccupancyDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<RoomOccupancyDto>> GetOccupancy(
            int id,
            CancellationToken cancellationToken)
        {
            var result = await _roomService.GetOccupancyAsync(id, cancellationToken);
            return Ok(result);
        }

        /// <summary>Добавление комнаты в общежитие.</summary>
        /// <remarks>
        /// Комнаты ведутся только в локальной системе: внешний API студентов сведений о размещении не содержит.
        /// Номер комнаты задаётся вручную и должен быть уникальным.
        /// </remarks>
        /// <param name="request">Номер комнаты и вместимость.</param>
        /// <response code="201">Комната создана.</response>
        /// <response code="400">Некорректные параметры запроса.</response>
        /// <response code="401">Требуется авторизация.</response>
        /// <response code="403">Недостаточно прав.</response>
        /// <response code="409">Комната с таким номером уже существует.</response>
        [HttpPost]
        [Authorize(Policy = AuthPolicies.EmployeeOnly)]
        [ProducesResponseType(typeof(RoomDetailsDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<RoomDetailsDto>> Create(
            [FromBody] CreateRoomRequestDto request,
            CancellationToken cancellationToken)
        {
            var result = await _roomService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = result.RoomNumberId }, result);
        }

        /// <summary>Изменение вместимости комнаты.</summary>
        /// <param name="id">Номер комнаты.</param>
        /// <param name="request">Новая вместимость.</param>
        /// <response code="200">Комната обновлена.</response>
        /// <response code="400">Некорректные параметры запроса.</response>
        /// <response code="401">Требуется авторизация.</response>
        /// <response code="403">Недостаточно прав.</response>
        /// <response code="404">Комната не найдена.</response>
        /// <response code="409">Вместимость меньше числа проживающих.</response>
        [HttpPut("{id:int}")]
        [Authorize(Policy = AuthPolicies.EmployeeOnly)]
        [ProducesResponseType(typeof(RoomDetailsDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<RoomDetailsDto>> Update(
            int id,
            [FromBody] UpdateRoomRequestDto request,
            CancellationToken cancellationToken)
        {
            var result = await _roomService.UpdateAsync(id, request, cancellationToken);
            return Ok(result);
        }

        /// <summary>Удаление комнаты.</summary>
        /// <remarks>Удаление запрещено, если в комнате проживают студенты или есть записи переселений.</remarks>
        /// <param name="id">Номер комнаты.</param>
        /// <response code="204">Комната удалена.</response>
        /// <response code="401">Требуется авторизация.</response>
        /// <response code="403">Недостаточно прав.</response>
        /// <response code="404">Комната не найдена.</response>
        /// <response code="409">В комнате есть проживающие или история переселений.</response>
        [HttpDelete("{id:int}")]
        [Authorize(Policy = AuthPolicies.EmployeeOnly)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            await _roomService.DeleteAsync(id, cancellationToken);
            return NoContent();
        }
    }
}
