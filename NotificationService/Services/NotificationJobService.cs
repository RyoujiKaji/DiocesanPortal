using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NotificationService.Data;
using NotificationService.Data.Models;

namespace NotificationService.Services
{
    public interface INotificationJobService
    {
        Task ProcessAsync(string dedupeKey, string templateCode, string? userId,
            string recipientEmail, string recipientName, string subject, string body,
            object payload, CancellationToken cancellationToken = default);
    }

    public class NotificationJobService(AppDbContext db, ISmtpEmailSender sender, ILogger<NotificationJobService> logger) : INotificationJobService
    {
        public async Task ProcessAsync(string dedupeKey, string templateCode, string? userId,
            string recipientEmail, string recipientName, string subject, string body,
            object payload, CancellationToken cancellationToken = default)
        {
            var existing = await db.NotificationJobs
                .FirstOrDefaultAsync(j => j.DedupeKey == dedupeKey, cancellationToken);
            if (existing is not null)
            {
                logger.LogInformation("Notification job with dedupe key {DedupeKey} already exists, skipping", dedupeKey);
                return;
            }

            var job = new NotificationJob
            {
                DedupeKey = dedupeKey,
                TemplateCode = templateCode,
                UserId = userId,
                RecipientEmail = recipientEmail,
                RecipientName = recipientName,
                PayloadJson = JsonSerializer.Serialize(payload),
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
