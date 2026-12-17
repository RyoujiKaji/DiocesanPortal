using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using VolunteerService.Common;
using VolunteerService.Contracts.Responses;
using VolunteerService.Services;

namespace VolunteerService.Controllers
{
    [ApiController]
    [Route("rewards")]
    public class RewardsController : ControllerBase
    {
        private readonly IVolunteerService _volunteerService;

        public RewardsController(IVolunteerService volunteerService)
        {
            _volunteerService = volunteerService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(RewardDto[]), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        public async Task<IActionResult> GetRewards(CancellationToken ct)
        {
            string userId;
            try
            {
                userId = HttpContext.GetUserId();
            }
            catch (UnauthenticatedException)
            {
                return Unauthorized(VolunteerService.Common.ProblemDetailsFactory.Create(401, "UNAUTHENTICATED", "User is not authenticated", "UNAUTHENTICATED"));
            }

            var rewards = await _volunteerService.GetRewardsAsync(ct);
            return Ok(rewards.ToArray());
        }
    }
}
