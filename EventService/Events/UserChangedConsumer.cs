using Contracts.Events;
using EventService.Data;
using EventService.Data.Models;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace EventService.Events
{
    public class UserChangedConsumer : IConsumer<UserChanged>
    {
        private readonly AppDbContext _db;
        private readonly ILogger<UserChangedConsumer> _logger;

        public UserChangedConsumer(AppDbContext db, ILogger<UserChangedConsumer> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task Consume(ConsumeContext<UserChanged> context)
        {
            var message = context.Message;

            await using var transaction = await _db.Database.BeginTransactionAsync(context.CancellationToken);

            var existing = await _db.UserProjections
                .FirstOrDefaultAsync(p => p.UserId == message.UserId, context.CancellationToken);
            if (existing != null)
            {
                existing.FullName = message.FullName;
                existing.Email = message.Email;
            }
            else
            {
                _db.UserProjections.Add(new UserProjection
                {
                    UserId = message.UserId,
                    FullName = message.FullName,
                    Email = message.Email,
                });
            }

            await _db.SaveChangesAsync(context.CancellationToken);

            await transaction.CommitAsync(context.CancellationToken);

            _logger.LogInformation("Projected user {UserId}", message.UserId);
        }
    }
}