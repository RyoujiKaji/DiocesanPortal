namespace VolunteerService.Repositories
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.EntityFrameworkCore;
    using VolunteerService.Data;
    using VolunteerService.Data.Models;
    using VolunteerService.Repositories.Interfaces;

    public class HourTransactionRepository : IHourTransactionRepository
    {
        private readonly AppDbContext _context;

        public HourTransactionRepository(AppDbContext context)
        {
            _context = context;
        }

        public Task AddAsync(HourTransaction transaction, CancellationToken cancellationToken = default)
        {
            _context.HourTransactions.Add(transaction);
            return Task.CompletedTask;
        }

        public async Task<IReadOnlyList<HourTransaction>> GetByUserIdAsync(string userId,
            CancellationToken cancellationToken = default)
        {
            return await _context.HourTransactions
                .AsNoTracking()
                .Where(t => t.UserId == userId)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync(cancellationToken);
        }
    }
}
