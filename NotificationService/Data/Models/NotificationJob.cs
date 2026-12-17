namespace NotificationService.Data.Models
{
    public class NotificationJob
    {
        public string Id { get; set; } = null!;
        public string DedupeKey { get; set; } = null!;
        public string TemplateCode { get; set; } = null!;
        public string? UserId { get; set; }
        public string RecipientEmail { get; set; } = null!;
        public string RecipientName { get; set; } = null!;
        public string PayloadJson { get; set; } = null!;
        public string Status { get; set; } = null!;
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset? SentAt { get; set; }
    }
}
