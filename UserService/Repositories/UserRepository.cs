namespace UserService.Data.Repositories
{
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.EntityFrameworkCore;
    using UserService.Data;
    using UserService.Data.Models;

    public class UserRepository : IUserRepository
    {
        private readonly AppDbContext _context;

        public UserRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<BaseUser?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
        {
            return await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        }

        public async Task<BaseUser?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
        {
            var normalized = NormalizeEmail(email);
            return await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Email == normalized, cancellationToken);
        }

        public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default)
        {
            var normalized = NormalizeEmail(email);
            return _context.Users
                .AsNoTracking()
                .AnyAsync(u => u.Email == normalized, cancellationToken);
        }

        public async Task<IReadOnlyList<BaseUser>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _context.Users
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        public async Task AddAsync(BaseUser user, CancellationToken cancellationToken = default)
        {
            await _context.Users.AddAsync(user, cancellationToken);
        }

        public async Task UpdateAsync(BaseUser user, CancellationToken cancellationToken = default)
        {
            _context.Users.Update(user);
            await Task.CompletedTask;
        }

        public async Task<VolunteerUser> UpgradeParticipantToVolunteerAsync(
            string userId,
            string? dobroRuId,
            CancellationToken cancellationToken = default)
        {
            var participant = await _context.Participants
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == userId, cancellationToken)
                ?? throw new InvalidOperationException($"Participant with id '{userId}' not found.");

            using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                await _context.Database.ExecuteSqlInterpolatedAsync($"""
                    DELETE FROM participants WHERE id = {userId};

                    INSERT INTO volunteers (id, parish_or_school, status, dobro_ru_id)
                    VALUES ({userId}, {participant.ParishOrSchool}, {participant.Status.ToString()}, {dobroRuId});

                    UPDATE users
                    SET role = 'Volunteer', updated_at = {DateTimeOffset.UtcNow}
                    WHERE id = {userId};
                    """, cancellationToken);

                await transaction.CommitAsync(cancellationToken);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }

            return await _context.Volunteers
                .AsNoTracking()
                .FirstAsync(v => v.Id == userId, cancellationToken);
        }

        private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
    }
}
