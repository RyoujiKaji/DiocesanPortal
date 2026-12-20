using Contracts.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using VolunteerService.Data;

namespace VolunteerService.Events
{
    public class UserChangedConsumer(AppDbContext db, ILogger<UserChangedConsumer> logger) : IConsumer<UserChanged>
    {
        public async Task Consume(ConsumeContext<UserChanged> context)
        {
            var message = context.Message;

            await using var transaction = await db.Database.BeginTransactionAsync(context.CancellationToken);

            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO user_projections (user_id, full_name, email)
                VALUES ({message.UserId}, {message.FullName}, {message.Email})
                ON CONFLICT (user_id) DO UPDATE
                SET full_name = EXCLUDED.full_name,
                    email = EXCLUDED.email;
                """, context.CancellationToken);

            await transaction.CommitAsync(context.CancellationToken);

            logger.LogInformation("Projected user {UserId}", message.UserId);
        }
    }
}