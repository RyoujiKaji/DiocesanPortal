namespace UserService.Data.Models
{
    public enum RegisteredRole
    {
        Participant = 1,
        Volunteer = 2,
        Staff = 3
    }

    public abstract class BaseUser
    {
        public string Id { get; set; } = null!;
        public RegisteredRole Role { get; protected set; }
        public string FullName { get; set; } = null!;
        public DateOnly BirthDate { get; set; }
        public string? VkId { get; set; }
        public string Phone { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string PasswordHash { get; set; } = null!; // хранит полный PHC-хэш Argon2id вместе с солью
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

        // Коллекция сессий пользователя
        public ICollection<RefreshSession> RefreshSessions { get; set; } = new List<RefreshSession>();
    }

}
