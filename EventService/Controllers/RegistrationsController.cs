using EventService.Common;
using EventService.Contracts.Requests;
using EventService.Contracts.Responses;
using EventService.Services;
using Microsoft.AspNetCore.Mvc;

namespace EventService.Controllers
{
    [ApiController]
    [Route("registrations")]
    public class RegistrationsController(IRegistrationService registrationService) : ControllerBase
    {
        [HttpPost]
        [ProducesResponseType(typeof(RegistrationDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Create(CreateRegistrationRequest request, CancellationToken cancellationToken)
        {
            if (!TryGetUser(out var userId))
            {
                return Unauthenticated();
            }

            if (HttpContext.IsStaff())
            {
                return Forbidden();
            }

            var dto = await registrationService.CreateAsync(userId, request.Role, request.EventId, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, dto);
        }

        [HttpGet("me")]
        [ProducesResponseType(typeof(RegistrationDto[]), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
        {
            if (!TryGetUser(out var userId))
            {
                return Unauthenticated();
            }

            return Ok(await registrationService.GetMineAsync(userId, cancellationToken));
        }

        [HttpGet("me/by-event/{eventId}")]
        [ProducesResponseType(typeof(RegistrationDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetMineForEvent(string eventId, CancellationToken cancellationToken)
        {
            if (!TryGetUser(out var userId))
            {
                return Unauthenticated();
            }

            return Ok(await registrationService.GetMineForEventAsync(userId, eventId, cancellationToken));
        }

        [HttpGet("by-event/{eventId}")]
        [ProducesResponseType(typeof(RegistrationDto[]), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetByEvent(string eventId, CancellationToken cancellationToken)
        {
            if (!TryGetUser(out _))
            {
                return Unauthenticated();
            }

            if (!HttpContext.IsStaff())
            {
                return Forbidden();
            }

            return Ok(await registrationService.GetByEventAsync(eventId, cancellationToken));
        }

        [HttpPost("{id}/approve")]
        [ProducesResponseType(typeof(RegistrationDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Approve(string id, CancellationToken cancellationToken)
        {
            if (!TryGetUser(out _) || !HttpContext.IsStaff())
            {
                return UnauthorizedOrForbidden();
            }

            return Ok(await registrationService.ApproveAsync(id, cancellationToken));
        }

        [HttpPost("{id}/reject")]
        [ProducesResponseType(typeof(RegistrationDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Reject(string id, CancellationToken cancellationToken)
        {
            if (!TryGetUser(out _) || !HttpContext.IsStaff())
            {
                return UnauthorizedOrForbidden();
            }

            return Ok(await registrationService.RejectAsync(id, cancellationToken));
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
            if (!TryGetUser(out _) || !HttpContext.IsStaff())
            {
                return UnauthorizedOrForbidden();
            }

            return Ok(await registrationService.AttendanceAsync(id, request.Attended, cancellationToken));
        }

        [HttpPost("{id}/cancel")]
        [ProducesResponseType(typeof(RegistrationDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Cancel(string id, CancellationToken cancellationToken)
        {
            if (!TryGetUser(out var userId))
            {
                return Unauthenticated();
            }

            return Ok(await registrationService.CancelAsync(id, userId, cancellationToken));
        }

        private bool TryGetUser(out string userId)
        {
            try
            {
                userId = HttpContext.GetUserId();
                return true;
            }
            catch (UnauthenticatedException)
            {
                userId = string.Empty;
                return false;
            }
        }

        private ObjectResult UnauthorizedOrForbidden()
        {
            return TryGetUser(out _)
                ? Forbidden()
                : Unauthenticated();
        }

        private ObjectResult Unauthenticated() =>
            new(EventProblemDetailsFactory.Unauthenticated())
            {
                StatusCode = StatusCodes.Status401Unauthorized
            };

        private ObjectResult Forbidden() =>
            new(EventProblemDetailsFactory.Forbidden())
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
    }
}