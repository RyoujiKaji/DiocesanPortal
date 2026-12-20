namespace VolunteerService.Data.Models
{
    public class UserProjection
    {
        public string UserId { get; set; } = null!;
        public string FullName { get; set; } = null!;
        public string Email { get; set; } = null!;
    }
}