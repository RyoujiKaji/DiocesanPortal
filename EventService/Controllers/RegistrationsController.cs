using EventService.Common;
using EventService.Contracts.Requests;
using EventService.Contracts.Responses;
using EventService.Services;
using Microsoft.AspNetCore.Mvc;

namespace EventService.Controllers
{
    [ApiController]
    [Route("registrations")]
    public class RegistrationsController : ControllerBase
    {
        private readonly IRegistrationService _registrationService;

        public RegistrationsController(IRegistrationService registrationService)
        {
            _registrationService = registrationService;
        }

        [HttpPost]
        [ProducesResponseType(typeof(RegistrationDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Create(CreateRegistrationRequest request, CancellationToken cancellationToken)
        {
            string userId;
            try
            {
                userId = HttpContext.GetUserId();
            }
            catch (UnauthenticatedException)
            {
                Response.StatusCode = 401;
                return this.Unauthenticated();
            }

            if (HttpContext.IsStaff())
            {
                Response.StatusCode = 403;
                return this.ForbiddenResult();
            }

            try
            {
                var dto = await _registrationService.CreateAsync(userId, request.Role, request.EventId, cancellationToken);
                return StatusCode(StatusCodes.Status201Created, dto);
            }
            catch (AppException ex)
            {
                Response.StatusCode = ex.StatusCode;
                return this.ProblemFromAppException(ex);
            }
        }

        [HttpGet("me")]
        [ProducesResponseType(typeof(RegistrationDto[]), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
        {
            string userId;
            try
            {
                userId = HttpContext.GetUserId();
            }
            catch (UnauthenticatedException)
            {
                Response.StatusCode = 401;
                return this.Unauthenticated();
            }

            try
            {
                return Ok(await _registrationService.GetMineAsync(userId, cancellationToken));
            }
            catch (AppException ex)
            {
                Response.StatusCode = ex.StatusCode;
                return this.ProblemFromAppException(ex);
            }
        }

        [HttpGet("me/by-event/{eventId}")]
        [ProducesResponseType(typeof(RegistrationDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetMineForEvent(string eventId, CancellationToken cancellationToken)
        {
            string userId;
            try
            {
                userId = HttpContext.GetUserId();
            }
            catch (UnauthenticatedException)
            {
                Response.StatusCode = 401;
                return this.Unauthenticated();
            }

            try
            {
                return Ok(await _registrationService.GetMineForEventAsync(userId, eventId, cancellationToken));
            }
            catch (AppException ex)
            {
                Response.StatusCode = ex.StatusCode;
                return this.ProblemFromAppException(ex);
            }
        }

        [HttpGet("by-event/{eventId}")]
        [ProducesResponseType(typeof(RegistrationDto[]), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetByEvent(string eventId, CancellationToken cancellationToken)
        {
            string userId;
            try
            {
                userId = HttpContext.GetUserId();
            }
            catch (UnauthenticatedException)
            {
                Response.StatusCode = 401;
                return this.Unauthenticated();
            }

            if (!HttpContext.IsStaff())
            {
                Response.StatusCode = 403;
                return this.ForbiddenResult();
            }

            try
            {
                return Ok(await _registrationService.GetByEventAsync(eventId, cancellationToken));
            }
            catch (AppException ex)
            {
                Response.StatusCode = ex.StatusCode;
                return this.ProblemFromAppException(ex);
            }
        }

        [HttpPost("{id}/approve")]
        [ProducesResponseType(typeof(RegistrationDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Approve(string id, CancellationToken cancellationToken)
        {
            string userId;
            try
            {
                userId = HttpContext.GetUserId();
            }
            catch (UnauthenticatedException)
            {
                Response.StatusCode = 401;
                return this.Unauthenticated();
            }

            if (!HttpContext.IsStaff())
            {
                Response.StatusCode = 403;
                return this.ForbiddenResult();
            }

            try
            {
                return Ok(await _registrationService.ApproveAsync(id, cancellationToken));
            }
            catch (AppException ex)
            {
                Response.StatusCode = ex.StatusCode;
                return this.ProblemFromAppException(ex);
            }
        }

        [HttpPost("{id}/reject")]
        [ProducesResponseType(typeof(RegistrationDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Reject(string id, CancellationToken cancellationToken)
        {
            string userId;
            try
            {
                userId = HttpContext.GetUserId();
            }
            catch (UnauthenticatedException)
            {
                Response.StatusCode = 401;
                return this.Unauthenticated();
            }

            if (!HttpContext.IsStaff())
            {
                Response.StatusCode = 403;
                return this.ForbiddenResult();
            }

            try
            {
                return Ok(await _registrationService.RejectAsync(id, cancellationToken));
            }
            catch (AppException ex)
            {
                Response.StatusCode = ex.StatusCode;
                return this.ProblemFromAppException(ex);
            }
        }

        [HttpPost("{id}/attendance")]
        [ProducesResponseType(typeof(RegistrationDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Attendance(string id, AttendanceRequest request, CancellationToken cancellationToken)
        {
            string userId;
            try
            {
                userId = HttpContext.GetUserId();
            }
            catch (UnauthenticatedException)
            {
                Response.StatusCode = 401;
                return this.Unauthenticated();
            }

            if (!HttpContext.IsStaff())
            {
                Response.StatusCode = 403;
                return this.ForbiddenResult();
            }

            try
            {
                return Ok(await _registrationService.AttendanceAsync(id, request.Attended, cancellationToken));
            }
            catch (AppException ex)
            {
                Response.StatusCode = ex.StatusCode;
                return this.ProblemFromAppException(ex);
            }
        }

        [HttpPost("{id}/cancel")]
        [ProducesResponseType(typeof(RegistrationDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Cancel(string id, CancellationToken cancellationToken)
        {
            string userId;
            try
            {
                userId = HttpContext.GetUserId();
            }
            catch (UnauthenticatedException)
            {
                Response.StatusCode = 401;
                return this.Unauthenticated();
            }

            try
            {
                return Ok(await _registrationService.CancelAsync(id, userId, cancellationToken));
            }
            catch (AppException ex)
            {
                Response.StatusCode = ex.StatusCode;
                return this.ProblemFromAppException(ex);
            }
        }
    }
}
