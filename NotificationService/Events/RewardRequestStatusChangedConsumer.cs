using Contracts.Events;
using MassTransit;
using NotificationService.Services;
using NotificationService.Services.Interfaces;

namespace NotificationService.Events
{
    public class RewardRequestStatusChangedConsumer(
        INotificationJobService jobService,
        IRequestClient<UserShortRequest> requestClient,
        ILogger<RewardRequestStatusChangedConsumer> logger) : IConsumer<RewardRequestStatusChanged>
    {
        public async Task Consume(ConsumeContext<RewardRequestStatusChanged> context)
        {
            var message = context.Message;
            var profile = await UserLookup.ResolveAsync(requestClient, message.UserId, context.CancellationToken);

            var russianStatus = EmailTemplates.StatusToRussian(message.Status);
            var (subject, body) = EmailTemplates.Render(
                EmailTemplates.RewardStatus,
                profile.FullName,
                rewardTitle: message.RewardTitle,
                status: russianStatus);

            await jobService.ProcessAsync(
                message.UserId,
                EmailTemplates.RewardStatus,
                profile.Email,
                subject,
                body,
                context.CancellationToken);

            logger.LogInformation("Processed RewardRequestStatusChanged for reward request {RewardRequestId} status {Status}", message.RewardRequestId, message.Status);
        }
    }
}
