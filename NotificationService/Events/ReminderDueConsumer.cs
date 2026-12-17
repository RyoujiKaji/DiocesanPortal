using Contracts.Events;
using MassTransit;
using NotificationService.Services;

namespace NotificationService.Events
{
    public class ReminderDueConsumer(
        INotificationJobService jobService,
        ILogger<ReminderDueConsumer> logger) : IConsumer<ReminderDue>
    {
        public async Task Consume(ConsumeContext<ReminderDue> context)
        {
            var message = context.Message;
            var dedupeKey = $"reminder:{message.EventId}:{message.UserId}";

            var (subject, body) = EmailTemplates.Render(
                EmailTemplates.Reminder,
                message.RecipientFullName,
                eventTitle: message.EventTitle,
                eventStartAt: message.EventStartAt);

            await jobService.ProcessAsync(
                dedupeKey,
                EmailTemplates.Reminder,
                message.UserId,
                message.RecipientEmail,
                message.RecipientFullName,
                subject,
                body,
                message,
                context.CancellationToken);

            logger.LogInformation("Processed ReminderDue for event {EventId} user {UserId}", message.EventId, message.UserId);
        }
    }
}
