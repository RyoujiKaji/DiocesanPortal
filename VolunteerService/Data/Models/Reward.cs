namespace VolunteerService.Data.Models
{
    public class Reward
    {
        public string Id { get; set; } = null!;
        public string Title { get; set; } = null!;
        public string Description { get; set; } = null!;
        public int CostPoints { get; set; }
        public string? ImageUrl { get; set; }
        public bool Available { get; set; }

        public ICollection<RewardRequest> Requests { get; set; } = new List<RewardRequest>();
    }
}
