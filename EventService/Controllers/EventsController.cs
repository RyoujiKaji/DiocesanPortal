using EventService.Common;
using EventService.Contracts.Requests;
using EventService.Contracts.Responses;
using EventService.Services;
using Microsoft.AspNetCore.Mvc;

namespace EventService.Controllers
{
    [ApiController]
    [Route("events")]
    public class EventsController : ControllerBase
    {
        private readonly IEventService _eventService;

        public EventsController(IEventService eventService)
        {
            _eventService = eventService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(EventDto[]), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            if (!TryGetUser(out _))
            {
                return Unauthenticated();
            }

            return Ok(await _eventService.GetAllAsync(cancellationToken));
        }

        [HttpGet("{id}")]
        [ProducesResponseType(typeof(EventDto), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 404)]
        public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
        {
            if (!TryGetUser(out _))
            {
                return Unauthenticated();
            }

            return Ok(await _eventService.GetByIdAsync(id, cancellationToken));
        }

        [HttpGet("{id}/seats-left")]
        [ProducesResponseType(typeof(SeatsLeftDto), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 404)]
        public async Task<IActionResult> GetSeatsLeft(string id, CancellationToken cancellationToken)
        {
            if (!TryGetUser(out _))
            {
                return Unauthenticated();
            }

            return Ok(await _eventService.GetSeatsLeftAsync(id, cancellationToken));
        }

        [HttpPost]
        [ProducesResponseType(typeof(EventDto), 201)]
        [ProducesResponseType(typeof(ProblemDetails), 400)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 403)]
        public async Task<IActionResult> Create([FromBody] CreateEventRequest request, CancellationToken cancellationToken)
        {
            if (!TryGetUser(out _))
            {
                return Unauthenticated();
            }

            if (!HttpContext.IsStaff())
            {
                return Forbidden();
            }

            var eventDto = await _eventService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = eventDto.Id }, eventDto);
        }

        [HttpPatch("{id}")]
        [ProducesResponseType(typeof(EventDto), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 400)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 403)]
        [ProducesResponseType(typeof(ProblemDetails), 404)]
        public async Task<IActionResult> Update(string id, [FromBody] UpdateEventRequest request, CancellationToken cancellationToken)
        {
            if (!TryGetUser(out _))
            {
                return Unauthenticated();
            }

            if (!HttpContext.IsStaff())
            {
                return Forbidden();
            }

            return Ok(await _eventService.UpdateAsync(id, request, cancellationToken));
        }

        [HttpDelete("{id}")]
        [ProducesResponseType(204)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 403)]
        [ProducesResponseType(typeof(ProblemDetails), 404)]
        public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
        {
            if (!TryGetUser(out _))
            {
                return Unauthenticated();
            }

            if (!HttpContext.IsStaff())
            {
                return Forbidden();
            }

            await _eventService.DeleteAsync(id, cancellationToken);
            return NoContent();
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