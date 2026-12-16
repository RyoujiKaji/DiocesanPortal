using EventService.Contracts.Responses;
using EventService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventService.Controllers
{
    [ApiController]
    [Route("public/events")]
    public class PublicEventsController : ControllerBase
    {
        private readonly IEventService _eventService;

        public PublicEventsController(IEventService eventService)
        {
            _eventService = eventService;
        }

        [HttpGet("by-slug/{slug}")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(PublicEventDto), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 404)]
        public async Task<IActionResult> GetBySlug(string slug, CancellationToken cancellationToken)
        {
            return Ok(await _eventService.GetBySlugAsync(slug, cancellationToken));
        }
    }
}