namespace VolunteerService.Data.Repositories
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.EntityFrameworkCore;
    using VolunteerService.Data;
    using VolunteerService.Data.Models;

    public class VolunteerProfileRepository : IVolunteerProfileRepository
    {
        private readonly AppDbContext _context;

        public VolunteerProfileRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<VolunteerProfile?> GetByUserIdAsync(string userId,
            CancellationToken cancellationToken = default)
        {
            return await _context.VolunteerProfiles
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        }

        public async Task<VolunteerProfile?> GetByUserIdForUpdateAsync(string userId,
            CancellationToken cancellationToken = default)
        {
            return await _context.VolunteerProfiles
                .FromSqlRaw("SELECT * FROM volunteer_profiles WHERE user_id = {0} FOR UPDATE", userId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<VolunteerProfile>> GetByUserIdsAsync(IEnumerable<string> userIds,
            CancellationToken cancellationToken = default)
        {
            var ids = userIds.Distinct().ToList();
            if (ids.Count == 0)
            {
                return new List<VolunteerProfile>();
            }

            return await _context.VolunteerProfiles
                .AsNoTracking()
                .Where(p => ids.Contains(p.UserId))
                .ToListAsync(cancellationToken);
        }

        public Task AddAsync(VolunteerProfile profile, CancellationToken cancellationToken = default)
        {
            _context.VolunteerProfiles.Add(profile);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(VolunteerProfile profile, CancellationToken cancellationToken = default)
        {
            _context.VolunteerProfiles.Update(profile);
            return Task.CompletedTask;
        }
    }
}
