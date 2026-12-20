namespace VolunteerService.Repositories.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using VolunteerService.Data.Models;

    public interface IRewardRepository
    {
        Task<Reward?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Reward>> GetAllAsync(CancellationToken cancellationToken = default);
    }
}
