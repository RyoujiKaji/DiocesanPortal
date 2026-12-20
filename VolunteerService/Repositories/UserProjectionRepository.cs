namespace VolunteerService.Repositories
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.EntityFrameworkCore;
    using VolunteerService.Data;
    using VolunteerService.Data.Models;
    using VolunteerService.Repositories.Interfaces;

    public class UserProjectionRepository : IUserProjectionRepository
    {
        private readonly AppDbContext _context;

        public UserProjectionRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<UserProjection>> GetByUserIdsAsync(IEnumerable<string> userIds,
            CancellationToken cancellationToken = default)
        {
            var ids = userIds.Distinct().ToList();
            return await _context.UserProjections
                .AsNoTracking()
                .Where(p => ids.Contains(p.UserId))
                .ToListAsync(cancellationToken);
        }
    }
}