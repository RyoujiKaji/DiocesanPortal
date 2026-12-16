using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using UserService.Common;
using UserService.Contracts.Requests;
using UserService.Contracts.Responses;
using UserService.Services;

namespace UserService.Controllers
{
    [ApiController]
    [Route("users")]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly IAuthService _authService;

        public UsersController(IUserService userService, IAuthService authService)
        {
            _userService = userService;
            _authService = authService;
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

        [HttpGet("me")]
        [ProducesResponseType(typeof(UserDto), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 404)]
        public async Task<IActionResult> GetMe(CancellationToken ct)
        {
            string userId;
            try
            {
                userId = HttpContext.GetUserId();
            }
            catch (UnauthenticatedException)
            {
                Response.StatusCode = 401;
                return new ObjectResult(MakeProblem(401, "UNAUTHENTICATED", "User is not authenticated"));
            }

            try
            {
                var user = await _userService.GetMeAsync(userId, ct);
                return Ok(user);
            }
            catch (AppException ex)
            {
                Response.StatusCode = ex.StatusCode;
                return new ObjectResult(MakeProblem(ex.StatusCode, ex.Code, ex.Message));
            }
        }

        [HttpPatch("me")]
        [ProducesResponseType(typeof(UserDto), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 400)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 404)]
        public async Task<IActionResult> UpdateMe([FromBody] UpdateMeRequest request, CancellationToken ct)
        {
            string userId;
            try
            {
                userId = HttpContext.GetUserId();
            }
            catch (UnauthenticatedException)
            {
                Response.StatusCode = 401;
                return new ObjectResult(MakeProblem(401, "UNAUTHENTICATED", "User is not authenticated"));
            }

            try
            {
                var user = await _userService.UpdateMeAsync(userId, request, ct);
                return Ok(user);
            }
            catch (AppException ex)
            {
                Response.StatusCode = ex.StatusCode;
                return new ObjectResult(MakeProblem(ex.StatusCode, ex.Code, ex.Message));
            }
        }

        [HttpPost("me/upgrade-to-volunteer")]
        [ProducesResponseType(typeof(UserDto), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 400)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 403)]
        [ProducesResponseType(typeof(ProblemDetails), 404)]
        public async Task<IActionResult> UpgradeToVolunteer(
            [FromBody] UpgradeRequest? request,
            CancellationToken ct)
        {
            string userId;
            try
            {
                userId = HttpContext.GetUserId();
            }
            catch (UnauthenticatedException)
            {
                Response.StatusCode = 401;
                return new ObjectResult(MakeProblem(401, "UNAUTHENTICATED", "User is not authenticated"));
            }

            var userRole = HttpContext.GetRole();

            if (userRole != null && userRole.Equals("staff", System.StringComparison.OrdinalIgnoreCase))
            {
                Response.StatusCode = 403;
                return new ObjectResult(MakeProblem(403, "FORBIDDEN", "Staff cannot upgrade to volunteer"));
            }

            try
            {
                var user = await _userService.UpgradeToVolunteerAsync(userId, request, ct);
                return Ok(user);
            }
            catch (AppException ex)
            {
                Response.StatusCode = ex.StatusCode;
                return new ObjectResult(MakeProblem(ex.StatusCode, ex.Code, ex.Message));
            }
        }

        [HttpGet]
        [ProducesResponseType(typeof(UserDto[]), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 403)]
        public async Task<IActionResult> GetAll(CancellationToken ct)
        {
            if (!HttpContext.IsStaff())
            {
                Response.StatusCode = 403;
                return new ObjectResult(MakeProblem(403, "FORBIDDEN", "Access denied"));
            }

            var users = await _userService.GetAllAsync(ct);
            return Ok(users.ToArray());
        }

        [HttpGet("{id}")]
        [ProducesResponseType(typeof(UserDto), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 403)]
        [ProducesResponseType(typeof(ProblemDetails), 404)]
        public async Task<IActionResult> GetById(string id, CancellationToken ct)
        {
            var userId = HttpContext.GetUserIdSafe();

            if (userId == null && !HttpContext.IsStaff())
            {
                Response.StatusCode = 401;
                return new ObjectResult(MakeProblem(401, "UNAUTHENTICATED", "User is not authenticated"));
            }

            if (!HttpContext.IsStaff() && !string.Equals(userId, id, System.StringComparison.Ordinal))
            {
                Response.StatusCode = 403;
                return new ObjectResult(MakeProblem(403, "FORBIDDEN", "Access denied"));
            }

            try
            {
                var user = await _userService.GetByIdAsync(id, ct);
                return Ok(user);
            }
            catch (AppException ex)
            {
                Response.StatusCode = ex.StatusCode;
                return new ObjectResult(MakeProblem(ex.StatusCode, ex.Code, ex.Message));
            }
        }
    }
}
