using Contracts.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using VolunteerService.Data;
using VolunteerService.Data.Models;

namespace VolunteerService.Events
{
    public class UserChangedConsumer(AppDbContext db, ILogger<UserChangedConsumer> logger) : IConsumer<UserChanged>
    {
        public async Task Consume(ConsumeContext<UserChanged> context)
        {
            var message = context.Message;

            await using var transaction = await db.Database.BeginTransactionAsync(context.CancellationToken);

            var existing = await db.UserProjections
                .FirstOrDefaultAsync(p => p.UserId == message.UserId, context.CancellationToken);
            if (existing != null)
            {
                existing.FullName = message.FullName;
                existing.Email = message.Email;
            }
            else
            {
                db.UserProjections.Add(new UserProjection
                {
                    UserId = message.UserId,
                    FullName = message.FullName,
                    Email = message.Email,
                });
            }

            await db.SaveChangesAsync(context.CancellationToken);

            await transaction.CommitAsync(context.CancellationToken);

            logger.LogInformation("Projected user {UserId}", message.UserId);
        }
    }
}