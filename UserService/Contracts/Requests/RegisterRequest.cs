namespace UserService.Contracts.Requests
{
    public class RegisterRequest
    {
        public string FullName { get; set; } = null!;
        public DateOnly BirthDate { get; set; }
        public string Email { get; set; } = null!;
        public string Phone { get; set; } = null!;
        public string Password { get; set; } = null!;
        public string Role { get; set; } = null!;
        public string? ParishOrSchool { get; set; }
        public string? VkId { get; set; }
        public string? DobroRuId { get; set; }
    }
}
