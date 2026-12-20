namespace NotificationService.Services.Interfaces
{
    public interface ISmtpEmailSender
    {
        Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken = default);
    }
}
