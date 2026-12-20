using VolunteerService.Contracts.Requests;
using VolunteerService.Contracts.Responses;
using VolunteerService.Data.Models;

namespace VolunteerService.Services.Interfaces
{
    public interface IVolunteerService
    {
        Task<VolunteerProfile?> GetProfileAsync(string userId,
            CancellationToken cancellationToken = default);

        Task<VolunteerBalanceDto> CreateProfileAsync(string userId,
            CancellationToken cancellationToken = default);

        Task<VolunteerBalanceDto> GetBalanceAsync(string userId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<VolunteerBalanceDto>> GetBalancesAsync(IEnumerable<string> userIds,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<HourTransactionDto>> GetTransactionsAsync(string userId,
            CancellationToken cancellationToken = default);

        Task<HourTransactionDto> AccrueAsync(AccrueRequest request,
            CancellationToken cancellationToken = default);

        Task<RewardRequestDto> CreateRewardRequestAsync(string userId, string rewardId,
            string recipientEmail, string recipientName,
            CancellationToken cancellationToken = default);

        Task<RewardRequestDto> ApproveRewardRequestAsync(string id,
            CancellationToken cancellationToken = default);

        Task<RewardRequestDto> RejectRewardRequestAsync(string id,
            CancellationToken cancellationToken = default);

        Task<RewardRequestDto> FulfillRewardRequestAsync(string id,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<RewardRequestDto>> GetRewardRequestsByUserAsync(string userId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<RewardRequestDto>> GetAllRewardRequestsAsync(
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<RewardDto>> GetRewardsAsync(CancellationToken cancellationToken = default);
    }
}
