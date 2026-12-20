using Contracts.Events;
using MassTransit;
using NotificationService.Services;
using NotificationService.Services.Interfaces;

namespace NotificationService.Events
{
    public class RewardRequestStatusChangedConsumer(
        INotificationJobService jobService,
        ILogger<RewardRequestStatusChangedConsumer> logger) : IConsumer<RewardRequestStatusChanged>
    {
        public async Task Consume(ConsumeContext<RewardRequestStatusChanged> context)
        {
            var message = context.Message;
            var dedupeKey = $"reward-status:{message.RewardRequestId}:{message.Status}";

            var (subject, body) = EmailTemplates.Render(
                EmailTemplates.RewardStatus,
                message.RecipientFullName,
                rewardTitle: message.RewardTitle,
                status: message.Status);

            await jobService.ProcessAsync(
                dedupeKey,
                EmailTemplates.RewardStatus,
                message.UserId,
                message.RecipientEmail,
                message.RecipientFullName,
                subject,
                body,
                message,
                context.CancellationToken);

            logger.LogInformation("Processed RewardRequestStatusChanged for reward request {RewardRequestId} status {Status}", message.RewardRequestId, message.Status);
        }
    }
}
