using EventService.Contracts.Responses;
using EventService.Data.Models;

namespace EventService.Services.Interfaces
{
    public interface IRegistrationService
    {
        Task<RegistrationDto> CreateAsync(string userId, RegistrationRole role, string eventId, CancellationToken cancellationToken = default);

        Task<RegistrationDto> CancelAsync(string registrationId, string userId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<RegistrationDto>> GetMineAsync(string userId, CancellationToken cancellationToken = default);

        Task<RegistrationDto> GetMineForEventAsync(string userId, string eventId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<RegistrationDto>> GetByEventAsync(string eventId, CancellationToken cancellationToken = default);

        Task<RegistrationDto> ApproveAsync(string registrationId, CancellationToken cancellationToken = default);

        Task<RegistrationDto> RejectAsync(string registrationId, CancellationToken cancellationToken = default);

        Task<RegistrationDto> AttendanceAsync(string registrationId, bool attended, CancellationToken cancellationToken = default);
    }
}