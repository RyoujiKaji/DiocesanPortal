using Contracts.Events;
using MassTransit;
using NotificationService.Services;
using NotificationService.Services.Interfaces;

namespace NotificationService.Events
{
    public class RegistrationCreatedConsumer(
        INotificationJobService jobService,
        ILogger<RegistrationCreatedConsumer> logger) : IConsumer<RegistrationCreated>
    {
        public async Task Consume(ConsumeContext<RegistrationCreated> context)
        {
            var message = context.Message;
            var dedupeKey = $"registration-created:{message.RegistrationId}";

            var (subject, body) = EmailTemplates.Render(
                EmailTemplates.RegistrationCreated,
                message.RecipientFullName,
                eventTitle: message.EventTitle,
                eventStartAt: message.EventStartAt);

            await jobService.ProcessAsync(
                dedupeKey,
                EmailTemplates.RegistrationCreated,
                message.UserId,
                message.RecipientEmail,
                message.RecipientFullName,
                subject,
                body,
                message,
                context.CancellationToken);

            logger.LogInformation("Processed RegistrationCreated for registration {RegistrationId}", message.RegistrationId);
        }
    }
}
