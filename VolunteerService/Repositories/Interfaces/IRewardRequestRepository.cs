namespace VolunteerService.Repositories.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using VolunteerService.Data.Models;

    public interface IRewardRequestRepository
    {
        Task AddAsync(RewardRequest request, CancellationToken cancellationToken = default);

        Task<RewardRequest?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

        Task UpdateAsync(RewardRequest request, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<RewardRequest>> GetByUserIdAsync(string userId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<RewardRequest>> GetAllAsync(CancellationToken cancellationToken = default);
    }
}
