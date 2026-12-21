using Microsoft.EntityFrameworkCore;
using NotificationService.Data;
using NotificationService.Data.Models;
using NotificationService.Services.Interfaces;

namespace NotificationService.Services
{
    public class NotificationJobService(AppDbContext db, ISmtpEmailSender sender, ILogger<NotificationJobService> logger) : INotificationJobService
    {
        public async Task ProcessAsync(string userId, string templateCode, string recipientEmail,
            string subject, string body, CancellationToken cancellationToken = default)
        {
            var job = new NotificationJob
            {
                UserId = userId,
                TemplateCode = templateCode,
                Status = "pending",
                CreatedAt = DateTimeOffset.UtcNow
            };

            db.NotificationJobs.Add(job);
            await db.SaveChangesAsync(cancellationToken);

            try
            {
                await sender.SendAsync(recipientEmail, subject, body, cancellationToken);

                job.Status = "sent";
                job.SentAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync(cancellationToken);

                logger.LogInformation("Notification job {JobId} sent to {Recipient}", job.Id, recipientEmail);
            }
            catch (Exception ex)
            {
                job.Status = "failed";
                await db.SaveChangesAsync(cancellationToken);

                logger.LogError(ex, "Failed to send notification job {JobId} to {Recipient}: {Message}", job.Id, recipientEmail, ex.Message);
            }
        }
    }
}
