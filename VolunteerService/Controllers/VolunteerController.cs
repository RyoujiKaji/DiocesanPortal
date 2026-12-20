using Microsoft.AspNetCore.Mvc;
using VolunteerService.Common;
using VolunteerService.Contracts.Requests;
using VolunteerService.Contracts.Responses;
using VolunteerService.Services;
using VolunteerService.Services.Interfaces;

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
                return this.Unauthenticated();
            }

            if (!HttpContext.IsVolunteer())
            {
                return this.ForbiddenResult();
            }

            var balance = await _volunteerService.GetBalanceAsync(userId, ct);
            return Ok(balance);
        }

        [HttpGet("balances")]
        [ProducesResponseType(typeof(VolunteerBalanceDto[]), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 403)]
        public async Task<IActionResult> GetBalances([FromQuery(Name = "userIds")] string[]? userIds,
          CancellationToken ct)
        {
            if (!HttpContext.IsStaff())
            {
                return this.ForbiddenResult();
            }

            var parsedUserIds = ParseUserIds(userIds);
            var balances = await _volunteerService.GetBalancesAsync(parsedUserIds, ct);
            return Ok(balances.ToArray());
        }

        [HttpGet("transactions")]
        [ProducesResponseType(typeof(HourTransactionDto[]), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 401)]
        [ProducesResponseType(typeof(ProblemDetails), 403)]
        public async Task<IActionResult> GetTransactions(
            [FromQuery(Name = "userId")] string? targetUserId,
            CancellationToken ct)
        {
            string effectiveUserId;

            var requestedUserId = targetUserId?.Trim();
            if (!string.IsNullOrEmpty(requestedUserId) && HttpContext.IsStaff())
            {
                effectiveUserId = requestedUserId;
            }
            else
            {
                try
                {
                    effectiveUserId = HttpContext.GetUserId();
                }
                catch (UnauthenticatedException)
                {
                    return this.Unauthenticated();
                }
            }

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
            if (!HttpContext.IsStaff())
            {
                return this.ForbiddenResult();
            }

            try
            {
                var tx = await _volunteerService.AccrueAsync(request, ct);
                return new CreatedResult("", tx);
            }
            catch (AppException ex)
            {
                return this.ProblemFromAppException(ex);
            }
        }

        private static List<string> ParseUserIds(string[]? values)
        {
            if (values is not { Length: > 0 })
            {
                return [];
            }

            return values
                .Where(v => !string.IsNullOrWhiteSpace(v))
                .SelectMany(v => v.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .Distinct(StringComparer.Ordinal)
                .ToList();
        }

    }
}
