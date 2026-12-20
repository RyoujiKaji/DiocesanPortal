using UserService.Contracts.Responses;

namespace UserService.Contracts.Requests
{
    public class AuthResult
    {
        public UserDto UserDto { get; set; } = null!;
        public string AccessToken { get; set; } = null!;
        public DateTimeOffset AccessTokenExpiresAt { get; set; }
        public string RefreshToken { get; set; } = null!;
    }
}
