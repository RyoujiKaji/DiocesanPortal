using System.Threading;
using System.Threading.Tasks;
using UserService.Contracts.Requests;
using UserService.Contracts.Responses;

namespace UserService.Services
{
    public interface IAuthService
    {
        Task<AuthResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);

        Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);

        Task<(string AccessToken, DateTimeOffset ExpiresAt)> RefreshAsync(
            string? refreshToken,
            CancellationToken cancellationToken = default);

        Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken = default);
    }
}
