using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TotalControl.DTOs.Common;
using TotalControl.DTOs.Rooms;
using TotalControl.Infrastructure.Security;
using TotalControl.Services;

namespace TotalControl.Controllers
{
    /// <summary>Просмотр комнат общежития, проживающих студентов и заполненности.</summary>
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
    }
}
