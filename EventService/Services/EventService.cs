using EventService.Common;
using EventService.Contracts.Requests;
using EventService.Contracts.Responses;
using EventService.Data;
using EventService.Data.Models;
using EventService.Slug;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EventService.Services
{
    public class EventService : IEventService
    {
        private const int MaxSlugAttempts = 100;

        private readonly AppDbContext _db;

        public EventService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<IReadOnlyList<EventDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var events = await _db.Events
                .AsNoTracking()
                .OrderBy(e => e.StartAt)
                .ThenBy(e => e.Id)
                .ToListAsync(cancellationToken);

            return events.Select(ToDto).ToList();
        }

        public async Task<EventDto> GetByIdAsync(string id, CancellationToken cancellationToken = default)
        {
            var ev = await _db.Events
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
                ?? throw new AppException(404, "EVENT_NOT_FOUND", "Event not found");

            return ToDto(ev);
        }

        public async Task<PublicEventDto> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
        {
            var ev = await _db.Events
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Slug == slug, cancellationToken)
                ?? throw new AppException(404, "EVENT_NOT_FOUND", "Event not found");

            var seatsLeft = await GetSeatsLeftAsync(ev, cancellationToken);
            var dto = ToDto(ev);

            return new PublicEventDto
            {
                Id = dto.Id,
                Slug = dto.Slug,
                Title = dto.Title,
                Description = dto.Description,
                StartAt = dto.StartAt,
                EndAt = dto.EndAt,
                Format = dto.Format,
                EventType = dto.EventType,
                RequireParticipantModeration = dto.RequireParticipantModeration,
                Location = dto.Location,
                ParticipantLimit = dto.ParticipantLimit,
                VolunteerLimit = dto.VolunteerLimit,
                VolunteerRecruitmentOpen = dto.VolunteerRecruitmentOpen,
                CreatedAt = dto.CreatedAt,
                SeatsLeft = seatsLeft
            };
        }

        public async Task<SeatsLeftDto> GetSeatsLeftAsync(string eventId, CancellationToken cancellationToken = default)
        {
            var ev = await _db.Events
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == eventId, cancellationToken)
                ?? throw new AppException(404, "EVENT_NOT_FOUND", "Event not found");

            return await GetSeatsLeftAsync(ev, cancellationToken);
        }

        public async Task<EventDto> CreateAsync(CreateEventRequest request, CancellationToken cancellationToken = default)
        {
            ValidateCreateRequest(request);

            var baseSlug = SlugGenerator.Slugify(request.Title!.Trim());

            for (var attempt = 0; attempt < MaxSlugAttempts; attempt++)
            {
                var ev = new Event
                {
                    Slug = attempt == 0 ? baseSlug : $"{baseSlug}-{attempt}",
                    Title = request.Title.Trim(),
                    Description = request.Description!.Trim(),
                    StartAt = request.StartAt!.Value.ToUniversalTime(),
                    EndAt = request.EndAt!.Value.ToUniversalTime(),
                    Format = request.Format!.Value,
                    EventType = request.EventType!.Value,
                    RequireParticipantModeration = request.RequireParticipantModeration,
                    Location = request.Location.Trim(),
                    ParticipantLimit = request.ParticipantLimit,
                    VolunteerLimit = request.VolunteerLimit,
                    VolunteerRecruitmentOpen = request.VolunteerRecruitmentOpen,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                };

                _db.Events.Add(ev);

                try
                {
                    await _db.SaveChangesAsync(cancellationToken);
                    return ToDto(ev);
                }
                catch (DbUpdateException ex) when (IsSlugConflict(ex))
                {
                    _db.Entry(ev).State = EntityState.Detached;
                }
            }

            throw new AppException(409, "SLUG_CONFLICT", "Could not generate a unique event slug");
        }

        public async Task<EventDto> UpdateAsync(string id, UpdateEventRequest request, CancellationToken cancellationToken = default)
        {
            var ev = await _db.Events
                .FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
                ?? throw new AppException(404, "EVENT_NOT_FOUND", "Event not found");

            var hasChanges = false;

            if (request.Title is not null)
            {
                ev.Title = request.Title.Trim();
                hasChanges = true;
            }

            if (request.Description is not null)
            {
                ev.Description = request.Description.Trim();
                hasChanges = true;
            }

            if (request.StartAt is not null)
            {
                ev.StartAt = request.StartAt!.Value.ToUniversalTime();
                hasChanges = true;
            }

            if (request.EndAt is not null)
            {
                ev.EndAt = request.EndAt!.Value.ToUniversalTime();
                hasChanges = true;
            }

            if (request.Format is not null)
            {
                ev.Format = request.Format!.Value;
                hasChanges = true;
            }

            if (request.EventType is not null)
            {
                ev.EventType = request.EventType!.Value;
                hasChanges = true;
            }

            if (request.RequireParticipantModeration is not null)
            {
                ev.RequireParticipantModeration = request.RequireParticipantModeration!.Value;
                hasChanges = true;
            }

            if (request.Location is not null)
            {
                ev.Location = request.Location.Trim();
                hasChanges = true;
            }

            if (request.ParticipantLimit is not null)
            {
                ev.ParticipantLimit = request.ParticipantLimit!.Value;
                hasChanges = true;
            }

            if (request.VolunteerLimit is not null)
            {
                ev.VolunteerLimit = request.VolunteerLimit!.Value;
                hasChanges = true;
            }

            if (request.VolunteerRecruitmentOpen is not null)
            {
                ev.VolunteerRecruitmentOpen = request.VolunteerRecruitmentOpen!.Value;
                hasChanges = true;
            }

            if (!hasChanges)
            {
                throw new AppException(400, "VALIDATION_ERROR", "No fields to update");
            }

            ValidateEvent(ev);
            ev.UpdatedAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);

            return ToDto(ev);
        }

        public async Task DeleteAsync(string id, CancellationToken cancellationToken = default)
        {
            var ev = await _db.Events
                .FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
                ?? throw new AppException(404, "EVENT_NOT_FOUND", "Event not found");

            _db.Events.Remove(ev);
            await _db.SaveChangesAsync(cancellationToken);
        }

        private async Task<SeatsLeftDto> GetSeatsLeftAsync(Event ev, CancellationToken cancellationToken)
        {
            var counts = await _db.Registrations
                .AsNoTracking()
                .Where(r => r.EventId == ev.Id &&
                            (r.Status == RegistrationStatus.Pending ||
                             r.Status == RegistrationStatus.Approved ||
                             r.Status == RegistrationStatus.Attended))
                .GroupBy(r => r.Role)
                .Select(g => new { Role = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken);

            var participants = counts.FirstOrDefault(x => x.Role == RegistrationRole.Participant)?.Count ?? 0;
            var volunteers = counts.FirstOrDefault(x => x.Role == RegistrationRole.Volunteer)?.Count ?? 0;

            return new SeatsLeftDto
            {
                Participants = Math.Max(0, ev.ParticipantLimit - participants),
                Volunteers = Math.Max(0, ev.VolunteerLimit - volunteers)
            };
        }

        private static void ValidateCreateRequest(CreateEventRequest request)
        {
            if (request.StartAt is null || request.EndAt is null || request.Format is null || request.EventType is null)
            {
                throw new AppException(400, "VALIDATION_ERROR", "StartAt, EndAt, Format and EventType are required");
            }

            if (request.EndAt.Value <= request.StartAt.Value)
            {
                throw new AppException(400, "VALIDATION_ERROR", "EndAt must be later than StartAt");
            }

            if (request.ParticipantLimit < 0 || request.VolunteerLimit < 0)
            {
                throw new AppException(400, "VALIDATION_ERROR", "Limits must not be negative");
            }

            if (string.IsNullOrWhiteSpace(request.Title))
            {
                throw new AppException(400, "VALIDATION_ERROR", "Title is required");
            }

            if (string.IsNullOrWhiteSpace(request.Location))
            {
                throw new AppException(400, "VALIDATION_ERROR", "Location is required");
            }
        }

        private static void ValidateEvent(Event ev)
        {
            if (string.IsNullOrWhiteSpace(ev.Title))
            {
                throw new AppException(400, "VALIDATION_ERROR", "Title is required");
            }

            if (string.IsNullOrWhiteSpace(ev.Location))
            {
                throw new AppException(400, "VALIDATION_ERROR", "Location is required");
            }

            if (ev.EndAt <= ev.StartAt)
            {
                throw new AppException(400, "VALIDATION_ERROR", "EndAt must be later than StartAt");
            }

            if (ev.ParticipantLimit < 0 || ev.VolunteerLimit < 0)
            {
                throw new AppException(400, "VALIDATION_ERROR", "Limits must not be negative");
            }
        }

        private static bool IsSlugConflict(DbUpdateException ex)
        {
            return ex.InnerException is PostgresException pg
                   && pg.SqlState == PostgresErrorCodes.UniqueViolation
                   && pg.ConstraintName is not null
                   && pg.ConstraintName.Contains("slug", StringComparison.OrdinalIgnoreCase);
        }

        private static EventDto ToDto(Event ev) => new()
        {
            Id = ev.Id,
            Slug = ev.Slug,
            Title = ev.Title,
            Description = ev.Description,
            StartAt = ev.StartAt,
            EndAt = ev.EndAt,
            Format = ev.Format,
            EventType = ev.EventType,
            RequireParticipantModeration = ev.RequireParticipantModeration,
            Location = ev.Location,
            ParticipantLimit = ev.ParticipantLimit,
            VolunteerLimit = ev.VolunteerLimit,
            VolunteerRecruitmentOpen = ev.VolunteerRecruitmentOpen,
            CreatedAt = ev.CreatedAt
        };
    }
}