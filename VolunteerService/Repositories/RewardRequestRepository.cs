namespace VolunteerService.Repositories
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.EntityFrameworkCore;
    using VolunteerService.Data;
    using VolunteerService.Data.Models;
    using VolunteerService.Repositories.Interfaces;

    public class RewardRequestRepository : IRewardRequestRepository
    {
        private readonly AppDbContext _context;

        public RewardRequestRepository(AppDbContext context)
        {
            _context = context;
        }

        public Task AddAsync(RewardRequest request, CancellationToken cancellationToken = default)
        {
            _context.RewardRequests.Add(request);
            return Task.CompletedTask;
        }

        public async Task<RewardRequest?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
        {
            return await _context.RewardRequests
                .AsNoTracking()
                .Include(r => r.Reward)
                .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        }

        public Task UpdateAsync(RewardRequest request, CancellationToken cancellationToken = default)
        {
            _context.RewardRequests.Update(request);
            return Task.CompletedTask;
        }

        public async Task<IReadOnlyList<RewardRequest>> GetByUserIdAsync(string userId,
            CancellationToken cancellationToken = default)
        {
            return await _context.RewardRequests
                .AsNoTracking()
                .Include(r => r.Reward)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<RewardRequest>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _context.RewardRequests
                .AsNoTracking()
                .Include(r => r.Reward)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync(cancellationToken);
        }
    }
}
