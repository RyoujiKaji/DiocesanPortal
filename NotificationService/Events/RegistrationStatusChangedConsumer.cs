using Contracts.Events;
using MassTransit;
using NotificationService.Services;
using NotificationService.Services.Interfaces;

namespace NotificationService.Events
{
    public class RegistrationStatusChangedConsumer(
        INotificationJobService jobService,
        ILogger<RegistrationStatusChangedConsumer> logger) : IConsumer<RegistrationStatusChanged>
    {
        public async Task Consume(ConsumeContext<RegistrationStatusChanged> context)
        {
            var message = context.Message;
            var dedupeKey = $"registration-status:{message.RegistrationId}:{message.Status}";

            var (subject, body) = EmailTemplates.Render(
                EmailTemplates.RegistrationStatus,
                message.RecipientFullName,
                eventTitle: message.EventTitle,
                status: message.Status);

            await jobService.ProcessAsync(
                dedupeKey,
                EmailTemplates.RegistrationStatus,
                message.UserId,
                message.RecipientEmail,
                message.RecipientFullName,
                subject,
                body,
                message,
                context.CancellationToken);

            logger.LogInformation("Processed RegistrationStatusChanged for registration {RegistrationId} status {Status}", message.RegistrationId, message.Status);
        }
    }
}
