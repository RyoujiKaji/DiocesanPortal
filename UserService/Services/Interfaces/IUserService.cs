using System.Collections.Generic;
using UserService.Contracts.Requests;
using UserService.Contracts.Responses;

namespace UserService.Services.Interfaces
{
    public interface IUserService
    {
        Task<UserDto> GetMeAsync(string userId, CancellationToken cancellationToken = default);

        Task<UserDto> UpdateMeAsync(string userId, UpdateMeRequest request, CancellationToken cancellationToken = default);

        Task<UserDto> UpgradeToVolunteerAsync(string userId, UpgradeRequest? request,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<UserDto>> GetAllAsync(CancellationToken cancellationToken = default);

        Task<IReadOnlyList<UserShortDto>> GetDisplayAsync(IEnumerable<string>? ids,
            CancellationToken cancellationToken = default);

        Task<UserDto> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    }
}
