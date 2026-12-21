namespace VolunteerService.Data.Models
{
    public class RewardRequest
    {
        public string Id { get; set; } = null!;
        public string UserId { get; set; } = null!;
        public string RewardId { get; set; } = null!;
        public int CostPoints { get; set; }
        public RewardRequestStatus Status { get; set; }
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

        public VolunteerProfile Profile { get; set; } = null!;
        public Reward Reward { get; set; } = null!;
        public ICollection<HourTransaction> RelatedTransactions { get; set; } = new List<HourTransaction>();
    }
}
