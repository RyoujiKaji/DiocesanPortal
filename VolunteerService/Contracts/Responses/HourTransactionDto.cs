namespace VolunteerService.Contracts.Responses
{
    public class HourTransactionDto
    {
        public string Id { get; set; } = null!;
        public string UserId { get; set; } = null!;
        public string? EventId { get; set; }
        public decimal Hours { get; set; }
        public int Points { get; set; }
        public string Type { get; set; } = null!;
        public string Note { get; set; } = null!;
        public DateTimeOffset CreatedAt { get; set; }
    }
}
