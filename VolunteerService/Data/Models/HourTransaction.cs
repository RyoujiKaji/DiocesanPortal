namespace VolunteerService.Data.Models
{
    public class HourTransaction
    {
        public string Id { get; set; } = null!;
        public string UserId { get; set; } = null!;
        public string? EventId { get; set; }
        public TransactionType Type { get; set; }
        public decimal Hours { get; set; }
        public int Points { get; set; }
        public string Note { get; set; } = null!;
        public string? RelatedRewardRequestId { get; set; }
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

        public VolunteerProfile Profile { get; set; } = null!;
        public RewardRequest? RelatedRewardRequest { get; set; }
    }
}
