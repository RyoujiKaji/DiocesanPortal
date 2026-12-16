namespace UserService.Data.Models
{
    public class RefreshSession
    {
        public string Id { get; set; } = null!; // генерируется в БД (gen_random_uuid()::text)
        public string UserId { get; set; } = null!;
        public string TokenHash { get; set; } = null!;
        public DateTimeOffset ExpiresAt { get; set; }
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

        // Навигационное свойство для связи 1:N с BaseUser
        public BaseUser User { get; set; } = null!;
    }

}
