namespace NotificationService.Services
{
    public interface ISmtpEmailSender
    {
        Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken = default);
    }
}
