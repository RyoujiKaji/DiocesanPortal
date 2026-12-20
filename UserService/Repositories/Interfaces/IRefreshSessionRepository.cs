namespace UserService.Repositories.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using UserService.Data.Models;

    public interface IRefreshSessionRepository
    {
        Task AddAsync(RefreshSession session, CancellationToken cancellationToken = default);

        Task<RefreshSession?> GetActiveByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);

        Task DeleteAsync(RefreshSession session, CancellationToken cancellationToken = default);

        Task DeleteExpiredForUserAsync(string userId, CancellationToken cancellationToken = default);
    }
}
