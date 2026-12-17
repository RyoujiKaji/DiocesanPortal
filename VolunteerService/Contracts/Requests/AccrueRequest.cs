namespace VolunteerService.Contracts.Requests
{
    public class AccrueRequest
    {
        public string UserId { get; set; } = null!;
        public string? EventId { get; set; }
        public decimal Hours { get; set; }
        public int Points { get; set; }
        public string Note { get; set; } = null!;
    }
}
