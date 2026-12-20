using Contracts.Events;
using EventService.Data;
using EventService.Data.Models;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace EventService.Services
{
    public class ReminderScheduler : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ReminderScheduler> _logger;

        public ReminderScheduler(
            IServiceScopeFactory scopeFactory,
            ILogger<ReminderScheduler> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);
        private static readonly TimeSpan WindowBefore = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan WindowAfter = TimeSpan.FromMinutes(5);

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(Interval);

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await ScanAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Reminder scan failed");
                }
            }
        }

        private async Task ScanAsync(CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var publishEndpoint = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();

            var now = DateTimeOffset.UtcNow;
            var from = now.AddHours(24).AddMinutes(-WindowBefore.TotalMinutes);
            var to = now.AddHours(24).AddMinutes(WindowAfter.TotalMinutes);

            var registrations = await db.Registrations
                .AsNoTracking()
                .Include(r => r.Event)
                .Where(r => r.Status == RegistrationStatus.Approved
                            && r.Event.StartAt >= from
                            && r.Event.StartAt <= to)
                .ToListAsync(cancellationToken);

            if (registrations.Count == 0)
            {
                return;
            }

            var userIds = registrations.Select(r => r.UserId).Distinct().ToList();
            var projections = await db.UserProjections
                .AsNoTracking()
                .Where(p => userIds.Contains(p.UserId))
                .ToDictionaryAsync(p => p.UserId, p => p, cancellationToken);

            foreach (var registration in registrations)
            {
                var projection = projections.GetValueOrDefault(registration.UserId);
                var message = new ReminderDue(
                    registration.Id,
                    registration.EventId,
                    registration.Event.Title,
                    registration.Event.StartAt,
                    registration.UserId,
                    projection?.Email ?? "",
                    projection?.FullName ?? "");

                try
                {
                    await publishEndpoint.Publish(message, cancellationToken);
                    _logger.LogInformation(
                        "Published ReminderDue for registration {RegistrationId} for event {EventId}",
                        registration.Id,
                        registration.EventId);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(
                        ex,
                        "Failed to publish ReminderDue for registration {RegistrationId}",
                        registration.Id);
                }
            }
        }
    }
}