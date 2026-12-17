namespace VolunteerService.Contracts.Responses
{
    public class RewardDto
    {
        public string Id { get; set; } = null!;
        public string Title { get; set; } = null!;
        public string Description { get; set; } = null!;
        public int CostPoints { get; set; }
        public string? Image { get; set; }
        public bool Available { get; set; }
    }
}
