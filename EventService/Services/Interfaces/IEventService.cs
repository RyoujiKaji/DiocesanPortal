using EventService.Contracts.Requests;
using EventService.Contracts.Responses;

namespace EventService.Services.Interfaces
{
    public interface IEventService
    {
        Task<IReadOnlyList<EventDto>> GetAllAsync(CancellationToken cancellationToken = default);

        Task<EventDto> GetByIdAsync(string id, CancellationToken cancellationToken = default);

        Task<PublicEventDto> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);

        Task<SeatsLeftDto> GetSeatsLeftAsync(string eventId, CancellationToken cancellationToken = default);

        Task<EventDto> CreateAsync(CreateEventRequest request, CancellationToken cancellationToken = default);

        Task<EventDto> UpdateAsync(string id, UpdateEventRequest request, CancellationToken cancellationToken = default);

        Task DeleteAsync(string id, CancellationToken cancellationToken = default);
    }
}