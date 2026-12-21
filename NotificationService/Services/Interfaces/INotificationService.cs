namespace NotificationService.Services.Interfaces
{
    public interface INotificationJobService
    {
        Task ProcessAsync(string userId, string templateCode, string recipientEmail,
            string subject, string body, CancellationToken cancellationToken = default);
    }
}
