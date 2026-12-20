namespace VolunteerService.Repositories.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using VolunteerService.Data.Models;

    public interface IUserProjectionRepository
    {
        Task<IReadOnlyList<UserProjection>> GetByUserIdsAsync(IEnumerable<string> userIds,
            CancellationToken cancellationToken = default);
    }
}