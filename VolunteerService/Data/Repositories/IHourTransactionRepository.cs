namespace VolunteerService.Data.Repositories
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using VolunteerService.Data.Models;

    public interface IHourTransactionRepository
    {
        Task AddAsync(HourTransaction transaction, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<HourTransaction>> GetByUserIdAsync(string userId,
            CancellationToken cancellationToken = default);
    }
}
