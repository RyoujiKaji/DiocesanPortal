using System.Threading;
using System.Threading.Tasks;
using UserService.Contracts.Requests;
using UserService.Contracts.Responses;
using UserService.Data.Models;

namespace UserService.Services
{
    public interface IUserService
    {
        Task<UserDto> GetMeAsync(string userId, CancellationToken cancellationToken = default);

        Task<UserDto> UpdateMeAsync(string userId, UpdateMeRequest request, CancellationToken cancellationToken = default);

        Task<UserDto> UpgradeToVolunteerAsync(string userId, UpgradeRequest? request,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<UserDto>> GetAllAsync(CancellationToken cancellationToken = default);

        Task<UserDto> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    }
}
