using Microsoft.AspNetCore.Mvc;
using UserService.Common;
using UserService.Contracts.Requests;
using UserService.Contracts.Responses;
using UserService.Services;
using UserService.Services.Interfaces;

namespace UserService.Controllers
{
    [ApiController]
    [Route("auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly bool _refreshCookieSecure;

        public AuthController(IAuthService authService, IConfiguration configuration)
        {
            _authService = authService;
            _refreshCookieSecure = configuration.GetValue("Auth:RefreshCookieSecure", true);
        }

        private static ProblemDetails MakeProblem(int statusCode, string code, string detail)
        {
            var problem = new ProblemDetails
            {
                Status = statusCode,
                Title = code,
                Detail = detail,
            };
            problem.Extensions["code"] = code;
            return problem;
        }

        [HttpPost("register")]
        [ProducesResponseType(typeof(AuthResponse), 201)]
        [ProducesResponseType(typeof(ProblemDetails), 400)]
        [ProducesResponseType(typeof(ProblemDetails), 409)]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
        {
            try
            {
                var result = await _authService.RegisterAsync(request, ct);
                SetRefreshCookie(result.RefreshToken);

                Response.StatusCode = 201;
                return new ObjectResult(new AuthResponse
                {
                    User = result.UserDto,
                    AccessToken = result.AccessToken,
                    AccessTokenExpiresAt = result.AccessTokenExpiresAt,
                });
            }
            catch (AppException ex)
            {
                Response.StatusCode = ex.StatusCode;
                return new ObjectResult(MakeProblem(ex.StatusCode, ex.Code, ex.Message));
            }
        }

        [HttpPost("login")]
        [ProducesResponseType(typeof(AuthResponse), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 403)]
        public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
        {
            try
            {
                var result = await _authService.LoginAsync(request, ct);
                SetRefreshCookie(result.RefreshToken);

                Response.StatusCode = 200;
                return new ObjectResult(new AuthResponse
                {
                    User = result.UserDto,
                    AccessToken = result.AccessToken,
                    AccessTokenExpiresAt = result.AccessTokenExpiresAt,
                });
            }
            catch (AppException ex)
            {
                Response.StatusCode = ex.StatusCode;
                return new ObjectResult(MakeProblem(ex.StatusCode, ex.Code, ex.Message));
            }
        }

        [HttpPost("refresh")]
        [ProducesResponseType(typeof(object), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 403)]
        public async Task<IActionResult> Refresh(CancellationToken ct)
        {
            var refreshToken = Request.Cookies["refresh_token"];

            try
            {
                var (accessToken, expiresAt) = await _authService.RefreshAsync(refreshToken, ct);

                Response.StatusCode = 200;
                return new ObjectResult(new
                {
                    accessToken,
                    accessTokenExpiresAt = expiresAt,
                });
            }
            catch (AppException ex)
            {
                Response.StatusCode = ex.StatusCode;
                return new ObjectResult(MakeProblem(ex.StatusCode, ex.Code, ex.Message));
            }
        }

        [HttpPost("logout")]
        [ProducesResponseType(204)]
        public async Task<IActionResult> Logout(CancellationToken ct)
        {
            var refreshToken = Request.Cookies["refresh_token"];

            await _authService.LogoutAsync(refreshToken, ct);

            Response.Cookies.Delete("refresh_token", new CookieOptions
            {
                Path = "/",
                SameSite = SameSiteMode.Lax,
                Secure = _refreshCookieSecure
            });

            return NoContent();
        }

        private void SetRefreshCookie(string refreshToken)
        {
            // Добавляем заголовок Set-Cookie в HTTP-ответ, чтобы браузер сохранил refresh_token
            // и автоматически прикреплял его к последующим запросам на этот же домен
            Response.Cookies.Append("refresh_token", refreshToken, new CookieOptions
            {
                // Запрещает JavaScript читать и менять куку
                HttpOnly = true,
                // браузер не отправляет куку в фоновых и POST-запросах с чужих сайтов, но сохраняет ее
                // при переходе по ссылке (GET)
                SameSite = SameSiteMode.Lax,
                // действует для всех путей домена
                Path = "/",
                // при true браузер шлет только по HTTPS
                Secure = _refreshCookieSecure,
                // Срок жизни
                Expires = DateTimeOffset.UtcNow.AddDays(7),
            });

        }
    }
}
