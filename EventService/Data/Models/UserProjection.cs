namespace EventService.Data.Models
{
    public class UserProjection
    {
        public string UserId { get; set; } = null!;
        public string FullName { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string Role { get; set; } = null!;
        public DateTimeOffset UpdatedAt { get; set; }
    }
}