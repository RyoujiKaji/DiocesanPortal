using Contracts.Events;
using MassTransit;
using NotificationService.Services;
using NotificationService.Services.Interfaces;

namespace NotificationService.Events
{
    public class RegistrationCreatedConsumer(
        INotificationJobService jobService,
        IRequestClient<UserShortRequest> requestClient,
        ILogger<RegistrationCreatedConsumer> logger) : IConsumer<RegistrationCreated>
    {
        public async Task Consume(ConsumeContext<RegistrationCreated> context)
        {
            var message = context.Message;
            var profile = await UserLookup.ResolveAsync(requestClient, message.UserId, context.CancellationToken);

            var (subject, body) = EmailTemplates.Render(
                EmailTemplates.RegistrationCreated,
                profile.FullName,
                eventTitle: message.EventTitle,
                eventStartAt: message.EventStartAt,
                status: message.Status);

            await jobService.ProcessAsync(
                message.UserId,
                EmailTemplates.RegistrationCreated,
                profile.Email,
                subject,
                body,
                context.CancellationToken);

            logger.LogInformation("Processed RegistrationCreated for registration {RegistrationId}", message.RegistrationId);
        }
    }
}
