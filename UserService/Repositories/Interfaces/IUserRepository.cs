namespace UserService.Repositories.Interfaces
{
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UserService.Contracts.Responses;
using UserService.Data.Models;

    public interface IUserRepository
    {
        Task<BaseUser?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

        Task<BaseUser?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);

        Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<BaseUser>> GetAllAsync(CancellationToken cancellationToken = default);

        Task<IReadOnlyList<UserShortDto>> GetDisplayAsync(CancellationToken cancellationToken = default);

        Task<IReadOnlyList<UserShortDto>> GetDisplayByIdsAsync(IEnumerable<string> ids,
            CancellationToken cancellationToken = default);

        Task AddAsync(BaseUser user, CancellationToken cancellationToken = default);

        Task UpdateAsync(BaseUser user, CancellationToken cancellationToken = default);

        Task<VolunteerUser> UpgradeParticipantToVolunteerAsync(
            string userId,
            string? dobroRuId,
            CancellationToken cancellationToken = default);
    }
}
