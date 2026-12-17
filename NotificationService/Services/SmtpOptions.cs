namespace NotificationService.Services
{
    public class SmtpOptions
    {
        public string Host { get; set; } = "localhost";
        public int Port { get; set; } = 25;
        public bool UseSsl { get; set; }
        public string? Username { get; set; }
        public string? Password { get; set; }
        public string From { get; set; } = "noreply@diocesan-portal.local";
        public string FromName { get; set; } = "Епархиальный портал";
    }
}
