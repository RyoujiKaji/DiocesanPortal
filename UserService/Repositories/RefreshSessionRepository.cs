namespace UserService.Data.Repositories
{
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.EntityFrameworkCore;
    using UserService.Data;
    using UserService.Data.Models;
    using UserService.Repositories.Interfaces;

    public class RefreshSessionRepository : IRefreshSessionRepository
    {
        private readonly AppDbContext _context;

        public RefreshSessionRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(RefreshSession session, CancellationToken cancellationToken = default)
        {
            await _context.RefreshSessions.AddAsync(session, cancellationToken);
        }

        public async Task<RefreshSession?> GetActiveByTokenHashAsync(
            string tokenHash,
            CancellationToken cancellationToken = default)
        {
            var now = DateTimeOffset.UtcNow;
            return await _context.RefreshSessions
                .Include(rs => rs.User)
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    rs => rs.TokenHash == tokenHash && rs.ExpiresAt > now,
                    cancellationToken);
        }

        public Task DeleteAsync(RefreshSession session, CancellationToken cancellationToken = default)
        {
            _context.RefreshSessions.Remove(session);
            return Task.CompletedTask;
        }

        public async Task DeleteExpiredForUserAsync(string userId, CancellationToken cancellationToken = default)
        {
            var now = DateTimeOffset.UtcNow;
            await _context.RefreshSessions
                .Where(rs => rs.UserId == userId && rs.ExpiresAt <= now)
                .ExecuteDeleteAsync(cancellationToken);
        }
    }
}
