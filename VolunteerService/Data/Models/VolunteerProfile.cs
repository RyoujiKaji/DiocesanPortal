namespace VolunteerService.Data.Models
{
    public class VolunteerProfile
    {
        public string UserId { get; set; } = null!;
        public decimal TotalHours { get; set; }
        public int PointsBalance { get; set; }
        public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

        public ICollection<HourTransaction> Transactions { get; set; } = new List<HourTransaction>();
    }
}
