using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TotalControl.DTOs.Auth;
using TotalControl.DTOs.Common;
using TotalControl.Infrastructure.Security;
using TotalControl.Services;

namespace TotalControl.Controllers
{
    /// <summary>Авторизация, выход из системы и сведения о текущем пользователе.</summary>
    [ApiController]
    [Route("api/v1/auth")]
    [Produces("application/json")]
    [Tags("Auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        /// <summary>Авторизация пользователя и получение JWT-токена.</summary>
        /// <remarks>
        /// Пример запроса:
        ///
        ///     POST /api/v1/auth/login
        ///     {
        ///       "login": "employee",
        ///       "password": "Employee#2026"
        ///     }
        ///
        /// Токен передаётся далее в заголовке <c>Authorization: Bearer &lt;token&gt;</c>.
        /// </remarks>
        /// <response code="200">Токен выдан, пользователь аутентифицирован.</response>
        /// <response code="400">Некорректные параметры запроса.</response>
        /// <response code="401">Неверный логин или пароль.</response>
        /// <response code="403">Учётная запись деактивирована.</response>
        [HttpPost("login")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<LoginResponseDto>> Login(
            [FromBody] LoginRequestDto request,
            CancellationToken cancellationToken)
        {
            var result = await _authService.LoginAsync(request, cancellationToken);
            return Ok(result);
        }

        /// <summary>Завершение сессии.</summary>
        /// <remarks>
        /// JWT является stateless-токеном: сервер фиксирует факт выхода в журнале аудита,
        /// а клиент удаляет токен у себя. Токен остаётся валидным до истечения срока.
        /// </remarks>
        /// <response code="200">Выход зафиксирован.</response>
        /// <response code="401">Требуется авторизация.</response>
        [HttpPost("logout")]
        [Authorize]
        [ProducesResponseType(typeof(LogoutResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<LogoutResponseDto>> Logout(CancellationToken cancellationToken)
        {
            var result = await _authService.LogoutAsync(cancellationToken);
            return Ok(result);
        }

        /// <summary>Информация о текущем пользователе.</summary>
        /// <response code="200">Сведения о пользователе.</response>
        /// <response code="401">Требуется авторизация.</response>
        [HttpGet("me")]
        [Authorize(Policy = AuthPolicies.Authenticated)]
        [ProducesResponseType(typeof(CurrentUserDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<CurrentUserDto>> Me(CancellationToken cancellationToken)
        {
            var result = await _authService.GetCurrentUserAsync(cancellationToken);
            return Ok(result);
        }
    }
}
