using System;
using System.Collections.Generic;
using System.Linq;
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
    [Route("volunteer")]
    public class VolunteerController : ControllerBase
    {
        private readonly IVolunteerService _volunteerService;

        public VolunteerController(IVolunteerService volunteerService)
        {
            _volunteerService = volunteerService;
        }

        private static IActionResult Problem(AppException ex) =>
            new ObjectResult(VolunteerService.Common.ProblemDetailsFactory.Create(ex.StatusCode, ex.Code, ex.Message, ex.Code))
            { StatusCode = ex.StatusCode };

        [HttpPost("profile")]
        [ProducesResponseType(typeof(VolunteerBalanceDto), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 403)]
        public async Task<IActionResult> CreateProfile(CancellationToken ct)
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
                return ForbiddenResult();
            }

            var balance = await _volunteerService.GetOrCreateProfileAsync(userId, ct);
            return Ok(balance);
        }

        [HttpGet("balance")]
        [ProducesResponseType(typeof(VolunteerBalanceDto), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 403)]
        public async Task<IActionResult> GetBalance(CancellationToken ct)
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
                return ForbiddenResult();
            }

            var balance = await _volunteerService.GetBalanceAsync(userId, ct);
            return Ok(balance);
        }

        [HttpGet("balances")]
        [ProducesResponseType(typeof(VolunteerBalanceDto[]), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 403)]
        public async Task<IActionResult> GetBalances(CancellationToken ct)
        {
            string? userId;
            try
            {
                userId = HttpContext.GetUserIdSafe();
            }
            catch
            {
                userId = null;
            }

            if (!HttpContext.IsStaff())
            {
                return ForbiddenResult();
            }

            var userIds = ParseUserIds(Request.Query["userIds"]);
            var balances = await _volunteerService.GetBalancesAsync(userIds, ct);
            return Ok(balances.ToArray());
        }

        [HttpGet("transactions")]
        [ProducesResponseType(typeof(HourTransactionDto[]), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 403)]
        public async Task<IActionResult> GetTransactions(CancellationToken ct)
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

            var isStaff = HttpContext.IsStaff();
            var targetUserId = Request.Query["userId"].FirstOrDefault();

            if (!isStaff && !string.IsNullOrEmpty(targetUserId))
            {
                return ForbiddenResult();
            }

            var effectiveUserId = isStaff && !string.IsNullOrEmpty(targetUserId) ? targetUserId : userId;

            var transactions = await _volunteerService.GetTransactionsAsync(effectiveUserId, ct);
            return Ok(transactions.ToArray());
        }

        [HttpPost("accruals")]
        [ProducesResponseType(typeof(HourTransactionDto), 201)]
        [ProducesResponseType(typeof(ProblemDetails), 400)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 403)]
        [ProducesResponseType(typeof(ProblemDetails), 404)]
        public async Task<IActionResult> Accrue([FromBody] AccrueRequest request, CancellationToken ct)
        {
            string staffUserId;
            try
            {
                staffUserId = HttpContext.GetUserId();
            }
            catch (UnauthenticatedException)
            {
                return Unauthorized(VolunteerService.Common.ProblemDetailsFactory.Create(401, "UNAUTHENTICATED", "User is not authenticated", "UNAUTHENTICATED"));
            }

            if (!HttpContext.IsStaff())
            {
                return ForbiddenResult();
            }

            try
            {
                var tx = await _volunteerService.AccrueAsync(staffUserId, request, ct);
                return new CreatedResult("", tx);
            }
            catch (AppException ex)
            {
                return Problem(ex);
            }
        }

        private static IActionResult ForbiddenResult() =>
            new ObjectResult(VolunteerService.Common.ProblemDetailsFactory.Forbidden()) { StatusCode = 403 };

        private static IList<string> ParseUserIds(Microsoft.Extensions.Primitives.StringValues values)
        {
            var result = new List<string>();
            foreach (var value in values)
            {
                if (string.IsNullOrWhiteSpace(value)) continue;
                foreach (var part in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    result.Add(part);
                }
            }

            return result;
        }
    }
}
