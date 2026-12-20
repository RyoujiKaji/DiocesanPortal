using Contracts.Events;
using MassTransit;
using NotificationService.Services;
using NotificationService.Services.Interfaces;

namespace NotificationService.Events
{
    public class RewardRequestCreatedConsumer(
        INotificationJobService jobService,
        ILogger<RewardRequestCreatedConsumer> logger) : IConsumer<RewardRequestCreated>
    {
        public async Task Consume(ConsumeContext<RewardRequestCreated> context)
        {
            var message = context.Message;
            var dedupeKey = $"reward-created:{message.RewardRequestId}";

            var (subject, body) = EmailTemplates.Render(
                EmailTemplates.RewardCreated,
                message.RecipientFullName,
                rewardTitle: message.RewardTitle,
                costPoints: message.CostPoints);

            await jobService.ProcessAsync(
                dedupeKey,
                EmailTemplates.RewardCreated,
                message.UserId,
                message.RecipientEmail,
                message.RecipientFullName,
                subject,
                body,
                message,
                context.CancellationToken);

            logger.LogInformation("Processed RewardRequestCreated for reward request {RewardRequestId}", message.RewardRequestId);
        }
    }
}
