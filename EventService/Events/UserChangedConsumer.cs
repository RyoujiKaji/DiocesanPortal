using Contracts.Events;
using EventService.Data;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace EventService.Events
{
    public class UserChangedConsumer(AppDbContext db, ILogger<UserChangedConsumer> logger) : IConsumer<UserChanged>
    {
        public async Task Consume(ConsumeContext<UserChanged> context)
        {
            var message = context.Message;

            await using var transaction = await db.Database.BeginTransactionAsync(context.CancellationToken);

            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO user_projections (user_id, full_name, email, role, updated_at)
                VALUES ({message.UserId}, {message.FullName}, {message.Email}, {message.Role}, {DateTimeOffset.UtcNow})
                ON CONFLICT (user_id) DO UPDATE
                SET full_name = EXCLUDED.full_name,
                    email = EXCLUDED.email,
                    role = EXCLUDED.role,
                    updated_at = EXCLUDED.updated_at;
                """, context.CancellationToken);

            await transaction.CommitAsync(context.CancellationToken);

            logger.LogInformation("Projected user {UserId} with role {Role}", message.UserId, message.Role);
        }
    }
}