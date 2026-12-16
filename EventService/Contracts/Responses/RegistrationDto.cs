using EventService.Data.Models;

namespace EventService.Contracts.Responses
{
    public class RegistrationDto
    {
        public string Id { get; set; } = null!;
        public string EventId { get; set; } = null!;
        public string UserId { get; set; } = null!;
        public RegistrationRole Role { get; set; }
        public RegistrationStatus Status { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }

        public string? FullName { get; set; }
        public string? Email { get; set; }
    }
}