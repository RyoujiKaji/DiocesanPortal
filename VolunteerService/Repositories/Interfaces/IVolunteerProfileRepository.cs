namespace VolunteerService.Repositories.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using VolunteerService.Data.Models;

    public interface IVolunteerProfileRepository
    {
        Task<VolunteerProfile?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);

        Task<VolunteerProfile?> GetByUserIdForUpdateAsync(string userId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<VolunteerProfile>> GetByUserIdsAsync(IEnumerable<string> userIds,
            CancellationToken cancellationToken = default);

        Task AddAsync(VolunteerProfile profile, CancellationToken cancellationToken = default);

        Task UpdateAsync(VolunteerProfile profile, CancellationToken cancellationToken = default);
    }
}
