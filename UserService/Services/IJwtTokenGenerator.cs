using System.Threading;
using System.Threading.Tasks;
using UserService.Data.Models;

namespace UserService.Services
{
    public interface IJwtTokenGenerator
    {
        (string AccessToken, DateTimeOffset ExpiresAt) GenerateAccessToken(BaseUser user);
    }
}
