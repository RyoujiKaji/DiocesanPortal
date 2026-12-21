using Contracts.Events;
using MassTransit;
using NotificationService.Services;
using NotificationService.Services.Interfaces;

namespace NotificationService.Events
{
    public class RegistrationStatusChangedConsumer(
        INotificationJobService jobService,
        IRequestClient<UserShortRequest> requestClient,
        ILogger<RegistrationStatusChangedConsumer> logger) : IConsumer<RegistrationStatusChanged>
    {
        public async Task Consume(ConsumeContext<RegistrationStatusChanged> context)
        {
            var message = context.Message;
            var profile = await UserLookup.ResolveAsync(requestClient, message.UserId, context.CancellationToken);

            var russianStatus = EmailTemplates.StatusToRussian(message.Status);
            var (subject, body) = EmailTemplates.Render(
                EmailTemplates.RegistrationStatus,
                profile.FullName,
                eventTitle: message.EventTitle,
                status: russianStatus);

            await jobService.ProcessAsync(
                message.UserId,
                EmailTemplates.RegistrationStatus,
                profile.Email,
                subject,
                body,
                context.CancellationToken);

            logger.LogInformation("Processed RegistrationStatusChanged for registration {RegistrationId} status {Status}", message.RegistrationId, message.Status);
        }
    }
}
