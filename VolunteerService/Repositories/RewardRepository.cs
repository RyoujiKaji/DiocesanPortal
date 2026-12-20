namespace VolunteerService.Repositories
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.EntityFrameworkCore;
    using VolunteerService.Data;
    using VolunteerService.Data.Models;
    using VolunteerService.Repositories.Interfaces;

    public class RewardRepository : IRewardRepository
    {
        private readonly AppDbContext _context;

        public RewardRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<Reward?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
        {
            return await _context.Rewards
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        }

        public async Task<IReadOnlyList<Reward>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _context.Rewards
                .AsNoTracking()
                .OrderBy(r => r.CostPoints)
                .ToListAsync(cancellationToken);
        }
    }
}
