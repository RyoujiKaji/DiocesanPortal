namespace EventService.Data.Models
{
    public enum RegistrationRole
    {
        Participant,
        Volunteer
    }

    public enum RegistrationStatus
    {
        Pending,
        Approved,
        Rejected,
        Attended,
        Cancelled
    }

    public class Registration
    {
        public string Id { get; set; } = null!;
        public string EventId { get; set; } = null!;
        public Event Event { get; set; } = null!;
        public string UserId { get; set; } = null!;
        public RegistrationRole Role { get; set; }
        public RegistrationStatus Status { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }
    }
}