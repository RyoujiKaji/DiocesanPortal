using Contracts.Events;
using MassTransit;
using NotificationService.Services;
using NotificationService.Services.Interfaces;

namespace NotificationService.Events
{
    public class RewardRequestCreatedConsumer(
        INotificationJobService jobService,
        IRequestClient<UserShortRequest> requestClient,
        ILogger<RewardRequestCreatedConsumer> logger) : IConsumer<RewardRequestCreated>
    {
        public async Task Consume(ConsumeContext<RewardRequestCreated> context)
        {
            var message = context.Message;
            var profile = await UserLookup.ResolveAsync(requestClient, message.UserId, context.CancellationToken);

            var (subject, body) = EmailTemplates.Render(
                EmailTemplates.RewardCreated,
                profile.FullName,
                rewardTitle: message.RewardTitle,
                costPoints: message.CostPoints);

            await jobService.ProcessAsync(
                message.UserId,
                EmailTemplates.RewardCreated,
                profile.Email,
                subject,
                body,
                context.CancellationToken);

            logger.LogInformation("Processed RewardRequestCreated for reward request {RewardRequestId}", message.RewardRequestId);
        }
    }
}
