namespace NotificationService.Services.Interfaces
{
    public interface INotificationJobService
    {
        Task ProcessAsync(string dedupeKey, string templateCode, string? userId,
            string recipientEmail, string recipientName, string subject, string body,
            object payload, CancellationToken cancellationToken = default);
    }
}
