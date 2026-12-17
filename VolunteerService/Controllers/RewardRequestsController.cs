using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using VolunteerService.Common;
using VolunteerService.Contracts.Requests;
using VolunteerService.Contracts.Responses;
using VolunteerService.Services;

namespace VolunteerService.Controllers
{
    [ApiController]
    [Route("reward-requests")]
    public class RewardRequestsController : ControllerBase
    {
        private readonly IVolunteerService _volunteerService;

        public RewardRequestsController(IVolunteerService volunteerService)
        {
            _volunteerService = volunteerService;
        }

        [HttpPost]
        [ProducesResponseType(typeof(RewardRequestDto), 201)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 403)]
        [ProducesResponseType(typeof(ProblemDetails), 404)]
        [ProducesResponseType(typeof(ProblemDetails), 409)]
        public async Task<IActionResult> CreateRewardRequest(
            [FromBody] CreateRewardRequestInput input,
            CancellationToken ct)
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

            if (!HttpContext.IsVolunteer())
            {
                return new ObjectResult(VolunteerService.Common.ProblemDetailsFactory.Forbidden()) { StatusCode = 403 };
            }

            var recipientEmail = HttpContext.GetClaim("email") ?? string.Empty;
            var recipientName = HttpContext.GetClaim("name") ?? string.Empty;

            var request = await _volunteerService.CreateRewardRequestAsync(
                userId, input.RewardId, recipientEmail, recipientName, ct);

            return new CreatedResult("", request);
        }

        [HttpGet("me")]
        [ProducesResponseType(typeof(RewardRequestDto[]), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 403)]
        public async Task<IActionResult> GetMyRewardRequests(CancellationToken ct)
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

            if (!HttpContext.IsVolunteer())
            {
                return new ObjectResult(VolunteerService.Common.ProblemDetailsFactory.Forbidden()) { StatusCode = 403 };
            }

            var requests = await _volunteerService.GetRewardRequestsByUserAsync(userId, ct);
            return Ok(requests.ToArray());
        }

        [HttpGet]
        [ProducesResponseType(typeof(RewardRequestDto[]), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 403)]
        public async Task<IActionResult> GetAllRewardRequests(CancellationToken ct)
        {
            if (!HttpContext.IsStaff())
            {
                return new ObjectResult(VolunteerService.Common.ProblemDetailsFactory.Forbidden()) { StatusCode = 403 };
            }

            var requests = await _volunteerService.GetAllRewardRequestsAsync(ct);
            return Ok(requests.ToArray());
        }

        [HttpPost("{id}/approve")]
        [ProducesResponseType(typeof(RewardRequestDto), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 403)]
        [ProducesResponseType(typeof(ProblemDetails), 404)]
        public async Task<IActionResult> Approve(string id, CancellationToken ct)
        {
            if (!HttpContext.IsStaff())
            {
                return new ObjectResult(VolunteerService.Common.ProblemDetailsFactory.Forbidden()) { StatusCode = 403 };
            }

            try
            {
                var request = await _volunteerService.ApproveRewardRequestAsync(id, ct);
                return Ok(request);
            }
            catch (AppException ex)
            {
                return new ObjectResult(VolunteerService.Common.ProblemDetailsFactory.Create(ex.StatusCode, ex.Code, ex.Message, ex.Code))
                { StatusCode = ex.StatusCode };
            }
        }

        [HttpPost("{id}/reject")]
        [ProducesResponseType(typeof(RewardRequestDto), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 403)]
        [ProducesResponseType(typeof(ProblemDetails), 404)]
        [ProducesResponseType(typeof(ProblemDetails), 409)]
        public async Task<IActionResult> Reject(string id, CancellationToken ct)
        {
            if (!HttpContext.IsStaff())
            {
                return new ObjectResult(VolunteerService.Common.ProblemDetailsFactory.Forbidden()) { StatusCode = 403 };
            }

            try
            {
                var request = await _volunteerService.RejectRewardRequestAsync(id, ct);
                return Ok(request);
            }
            catch (AppException ex)
            {
                return new ObjectResult(VolunteerService.Common.ProblemDetailsFactory.Create(ex.StatusCode, ex.Code, ex.Message, ex.Code))
                { StatusCode = ex.StatusCode };
            }
        }

        [HttpPost("{id}/fulfill")]
        [ProducesResponseType(typeof(RewardRequestDto), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 403)]
        [ProducesResponseType(typeof(ProblemDetails), 404)]
        [ProducesResponseType(typeof(ProblemDetails), 409)]
        public async Task<IActionResult> Fulfill(string id, CancellationToken ct)
        {
            if (!HttpContext.IsStaff())
            {
                return new ObjectResult(VolunteerService.Common.ProblemDetailsFactory.Forbidden()) { StatusCode = 403 };
            }

            try
            {
                var request = await _volunteerService.FulfillRewardRequestAsync(id, ct);
                return Ok(request);
            }
            catch (AppException ex)
            {
                return new ObjectResult(VolunteerService.Common.ProblemDetailsFactory.Create(ex.StatusCode, ex.Code, ex.Message, ex.Code))
                { StatusCode = ex.StatusCode };
            }
        }
    }
}
