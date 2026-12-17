namespace VolunteerService.Contracts.Responses
{
    public class VolunteerBalanceDto
    {
        public string UserId { get; set; } = null!;
        public decimal VolunteerHours { get; set; }
        public int Points { get; set; }
    }
}
