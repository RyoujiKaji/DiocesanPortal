using UserService.Data.Models;

namespace UserService.Contracts.Responses
{
    public class UserDto
    {
        public string Id { get; set; } = null!;
        public string Role { get; set; } = null!;
        public string FullName { get; set; } = null!;
        public DateOnly BirthDate { get; set; }
        public string? VkId { get; set; }
        public string Phone { get; set; } = null!;
        public string Email { get; set; } = null!;
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }

        public string? ParishOrSchool { get; set; }
        public string? Status { get; set; }

        public string? DobroRuId { get; set; }

        public StaffPosition? Position { get; set; }
        public DateTimeOffset? AppointedAt { get; set; }
        public string? Department { get; set; }
    }
}
