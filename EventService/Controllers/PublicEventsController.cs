using EventService.Common;
using EventService.Contracts.Responses;
using EventService.Services;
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
                return new ObjectResult(EventProblemDetailsFactory.FromAppException(ex));
            }

        }
    }
}