namespace VolunteerService.Contracts.Responses
{
    public class RewardRequestDto
    {
        public string Id { get; set; } = null!;
        public string UserId { get; set; } = null!;
        public string RewardId { get; set; } = null!;
        public int CostPoints { get; set; }
        public string Status { get; set; } = null!;
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }
        public string? UserName { get; set; }
        public string? UserEmail { get; set; }
    }
}
