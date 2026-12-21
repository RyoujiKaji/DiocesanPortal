namespace NotificationService.Data.Models
{
    public class NotificationJob
    {
        public string Id { get; set; } = null!;
        public string UserId { get; set; } = null!;
        public string TemplateCode { get; set; } = null!;
        public string Status { get; set; } = null!;
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset? SentAt { get; set; }
    }
}
