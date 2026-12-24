using EventService.Common;
using EventService.Contracts.Requests;
using EventService.Contracts.Responses;
using EventService.Services.Interfaces;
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
            try
            {
                return Ok(await _eventService.GetAllAsync(cancellationToken));
            }
            catch (AppException ex)
            {
                Response.StatusCode = ex.StatusCode;
                return this.ProblemFromAppException(ex);
            }
        }

        [HttpGet("{id}")]
        [ProducesResponseType(typeof(EventDto), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 404)]
        public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
        {
            try
            {
                return Ok(await _eventService.GetByIdAsync(id, cancellationToken));
            }
            catch (AppException ex)
            {
                Response.StatusCode = ex.StatusCode;
                return this.ProblemFromAppException(ex);
            }
        }

        [HttpGet("{id}/seats-left")]
        [ProducesResponseType(typeof(SeatsLeftDto), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 404)]
        public async Task<IActionResult> GetSeatsLeft(string id, CancellationToken cancellationToken)
        {
            try
            {
                return Ok(await _eventService.GetSeatsLeftAsync(id, cancellationToken));
            }
            catch (AppException ex)
            {
                Response.StatusCode = ex.StatusCode;
                return this.ProblemFromAppException(ex);
            }
        }

        [HttpPost]
        [ProducesResponseType(typeof(EventDto), 201)]
        [ProducesResponseType(typeof(ProblemDetails), 400)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 403)]
        public async Task<IActionResult> Create([FromBody] CreateEventRequest request, CancellationToken cancellationToken)
        {
            if (!HttpContext.IsStaff())
            {
                Response.StatusCode = 403;
                return this.ForbiddenResult();
            }

            try
            {
                var eventDto = await _eventService.CreateAsync(request, cancellationToken);
                return CreatedAtAction(nameof(GetById), new { id = eventDto.Id }, eventDto);
            }
            catch (AppException ex)
            {
                Response.StatusCode = ex.StatusCode;
                return this.ProblemFromAppException(ex);
            }
        }

        [HttpPatch("{id}")]
        [ProducesResponseType(typeof(EventDto), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 400)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 403)]
        [ProducesResponseType(typeof(ProblemDetails), 404)]
        public async Task<IActionResult> Update(string id, [FromBody] UpdateEventRequest request, CancellationToken cancellationToken)
        {
            if (!HttpContext.IsStaff())
            {
                Response.StatusCode = 403;
                return this.ForbiddenResult();
            }

            try
            {
                return Ok(await _eventService.UpdateAsync(id, request, cancellationToken));
            }
            catch (AppException ex)
            {
                Response.StatusCode = ex.StatusCode;
                return this.ProblemFromAppException(ex);
            }
        }

        [HttpDelete("{id}")]
        [ProducesResponseType(204)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 403)]
        [ProducesResponseType(typeof(ProblemDetails), 404)]
        public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
        {
            if (!HttpContext.IsStaff())
            {
                Response.StatusCode = 403;
                return this.ForbiddenResult();
            }

            try
            {
                await _eventService.DeleteAsync(id, cancellationToken);
                return NoContent();
            }
            catch (AppException ex)
            {
                Response.StatusCode = ex.StatusCode;
                return this.ProblemFromAppException(ex);
            }
        }
        [HttpGet("by-slug/{slug}")]
        [ProducesResponseType(typeof(PublicEventDto), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 404)]
        public async Task<IActionResult> GetBySlug(string slug, CancellationToken cancellationToken)
        {
            try
            {
                return Ok(await _eventService.GetBySlugAsync(slug, cancellationToken));
            }
            catch (AppException ex)
            {
                Response.StatusCode = ex.StatusCode;
                return this.ProblemFromAppException(ex);
            }
        }
    }
}
