using Contracts.Events;
using EventService.Common;
using EventService.Contracts.Responses;
using EventService.Data;
using EventService.Data.Models;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using EventModel = EventService.Data.Models.Event;

namespace EventService.Services
{
    public class RegistrationService(
        AppDbContext db,
        IPublishEndpoint publishEndpoint,
        ILogger<RegistrationService> logger) : IRegistrationService
    {
        private static readonly RegistrationStatus[] ActiveStatuses =
        [
            RegistrationStatus.Pending,
            RegistrationStatus.Approved,
            RegistrationStatus.Attended
        ];

        public async Task<RegistrationDto> CreateAsync(
            string userId,
            RegistrationRole role,
            string eventId,
            CancellationToken cancellationToken = default)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            var ev = await db.Events
                .FromSqlInterpolated($"SELECT * FROM events WHERE id = {eventId} FOR UPDATE")
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new AppException(404, "EVENT_NOT_FOUND", "Event not found");

            var duplicate = await db.Registrations.AnyAsync(
                r => r.EventId == ev.Id && r.UserId == userId && r.Status != RegistrationStatus.Cancelled,
                cancellationToken);

            if (duplicate)
            {
                throw new AppException(409, "DUPLICATE_REGISTRATION", "You already have a registration for this event");
            }

            if (role == RegistrationRole.Volunteer && !ev.VolunteerRecruitmentOpen)
            {
                throw new AppException(409, "VOLUNTEER_RECRUITMENT_CLOSED", "Volunteer recruitment is closed for this event");
            }

            var occupied = await db.Registrations.CountAsync(
                r => r.EventId == ev.Id && r.Role == role && ActiveStatuses.Contains(r.Status),
                cancellationToken);

            var limit = role == RegistrationRole.Volunteer ? ev.VolunteerLimit : ev.ParticipantLimit;
            if (occupied >= limit)
            {
                throw new AppException(409, "EVENT_FULL", $"No seats available for {role.ToString().ToLowerInvariant()}s");
            }

            var status = role == RegistrationRole.Volunteer
                ? RegistrationStatus.Pending
                : ev.RequireParticipantModeration
                    ? RegistrationStatus.Pending
                    : RegistrationStatus.Approved;

            var now = DateTimeOffset.UtcNow;
            var registration = new Registration
            {
                Id = Guid.NewGuid().ToString("N"),
                EventId = ev.Id,
                UserId = userId,
                Role = role,
                Status = status,
                CreatedAt = now,
                UpdatedAt = now
            };

            db.Registrations.Add(registration);

            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (IsDuplicateRegistration(ex))
            {
                throw new AppException(409, "DUPLICATE_REGISTRATION", "You already have a registration for this event");
            }

            await transaction.CommitAsync(cancellationToken);

            var projection = await GetProjectionAsync(userId, cancellationToken);
            var dto = ToDto(registration, projection);
            await PublishCreatedAsync(registration, ev, projection, cancellationToken);

            return dto;
        }

        public async Task<RegistrationDto> CancelAsync(
            string registrationId,
            string userId,
            CancellationToken cancellationToken = default)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            var registration = await LockRegistrationAsync(registrationId, cancellationToken)
                ?? throw new AppException(404, "REGISTRATION_NOT_FOUND", "Registration not found");

            if (registration.UserId != userId)
            {
                throw new AppException(403, "FORBIDDEN", "Cannot cancel someone else's registration");
            }

            var ev = await db.Events.AsNoTracking().FirstOrDefaultAsync(
                e => e.Id == registration.EventId,
                cancellationToken)
                ?? throw new AppException(404, "EVENT_NOT_FOUND", "Event not found");

            if (registration.Status is not (RegistrationStatus.Pending or RegistrationStatus.Approved))
            {
                throw new AppException(409, "INVALID_STATUS", "Only pending or approved registrations can be cancelled");
            }

            if (DateTimeOffset.UtcNow >= ev.StartAt)
            {
                throw new AppException(409, "CANNOT_CANCEL_AFTER_START", "Cancellation is only available before the event starts");
            }

            registration.Status = RegistrationStatus.Cancelled;
            registration.UpdatedAt = DateTimeOffset.UtcNow;

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            var projection = await GetProjectionAsync(registration.UserId, cancellationToken);
            var dto = ToDto(registration, projection);
            await PublishStatusChangedAsync(registration, ev, projection, cancellationToken);

            return dto;
        }

        public async Task<IReadOnlyList<RegistrationDto>> GetMineAsync(string userId, CancellationToken cancellationToken = default)
        {
            var registrations = await db.Registrations
                .AsNoTracking()
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .ThenByDescending(r => r.Id)
                .ToListAsync(cancellationToken);

            return await MapWithProjectionsAsync(registrations, cancellationToken);
        }

        public async Task<RegistrationDto> GetMineForEventAsync(
            string userId,
            string eventId,
            CancellationToken cancellationToken = default)
        {
            var registration = await db.Registrations
                .AsNoTracking()
                .Where(r => r.UserId == userId && r.EventId == eventId && r.Status != RegistrationStatus.Cancelled)
                .OrderByDescending(r => r.CreatedAt)
                .ThenByDescending(r => r.Id)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new AppException(404, "REGISTRATION_NOT_FOUND", "Registration not found");

            var projection = await GetProjectionAsync(userId, cancellationToken);
            return ToDto(registration, projection);
        }

        public async Task<IReadOnlyList<RegistrationDto>> GetByEventAsync(string eventId, CancellationToken cancellationToken = default)
        {
            var eventExists = await db.Events.AsNoTracking().AnyAsync(
                e => e.Id == eventId,
                cancellationToken);

            if (!eventExists)
            {
                throw new AppException(404, "EVENT_NOT_FOUND", "Event not found");
            }

            var registrations = await db.Registrations
                .AsNoTracking()
                .Where(r => r.EventId == eventId)
                .OrderByDescending(r => r.CreatedAt)
                .ThenByDescending(r => r.Id)
                .ToListAsync(cancellationToken);

            return await MapWithProjectionsAsync(registrations, cancellationToken);
        }

        public async Task<RegistrationDto> ApproveAsync(string registrationId, CancellationToken cancellationToken = default)
        {
            return await ChangeStatusAsync(registrationId, RegistrationStatus.Approved, cancellationToken);
        }

        public async Task<RegistrationDto> RejectAsync(string registrationId, CancellationToken cancellationToken = default)
        {
            return await ChangeStatusAsync(registrationId, RegistrationStatus.Rejected, cancellationToken);
        }

        public async Task<RegistrationDto> AttendanceAsync(
            string registrationId,
            bool attended,
            CancellationToken cancellationToken = default)
        {
            var target = attended ? RegistrationStatus.Attended : RegistrationStatus.Approved;

            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            var registration = await LockRegistrationAsync(registrationId, cancellationToken)
                ?? throw new AppException(404, "REGISTRATION_NOT_FOUND", "Registration not found");

            var ev = await db.Events.AsNoTracking().FirstOrDefaultAsync(
                e => e.Id == registration.EventId,
                cancellationToken)
                ?? throw new AppException(404, "EVENT_NOT_FOUND", "Event not found");

            if (registration.Status == target)
            {
                await transaction.CommitAsync(cancellationToken);
                return ToDto(registration, await GetProjectionAsync(registration.UserId, cancellationToken));
            }

            if (registration.Status is not (RegistrationStatus.Pending or RegistrationStatus.Approved))
            {
                throw new AppException(409, "INVALID_STATUS", "Only pending or approved registrations can be marked for attendance");
            }

            if (DateTimeOffset.UtcNow < ev.StartAt)
            {
                throw new AppException(409, "CANNOT_MARK_ATTENDANCE_BEFORE_START", "Attendance can only be marked after the event starts");
            }

            registration.Status = target;
            registration.UpdatedAt = DateTimeOffset.UtcNow;

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            var projection = await GetProjectionAsync(registration.UserId, cancellationToken);
            var dto = ToDto(registration, projection);
            await PublishStatusChangedAsync(registration, ev, projection, cancellationToken);

            return dto;
        }

        private async Task<RegistrationDto> ChangeStatusAsync(
            string registrationId,
            RegistrationStatus target,
            CancellationToken cancellationToken)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            var registration = await LockRegistrationAsync(registrationId, cancellationToken)
                ?? throw new AppException(404, "REGISTRATION_NOT_FOUND", "Registration not found");

            if (registration.Status == target)
            {
                await transaction.CommitAsync(cancellationToken);
                return ToDto(registration, await GetProjectionAsync(registration.UserId, cancellationToken));
            }

            if (registration.Status != RegistrationStatus.Pending)
            {
                throw new AppException(409, "INVALID_STATUS", "Only pending registrations can be approved or rejected");
            }

            var ev = await db.Events.AsNoTracking().FirstOrDefaultAsync(
                e => e.Id == registration.EventId,
                cancellationToken)
                ?? throw new AppException(404, "EVENT_NOT_FOUND", "Event not found");

            registration.Status = target;
            registration.UpdatedAt = DateTimeOffset.UtcNow;

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            var projection = await GetProjectionAsync(registration.UserId, cancellationToken);
            var dto = ToDto(registration, projection);
            await PublishStatusChangedAsync(registration, ev, projection, cancellationToken);

            return dto;
        }

        private async Task<Registration?> LockRegistrationAsync(string registrationId, CancellationToken cancellationToken)
        {
            return await db.Registrations
                .FromSqlInterpolated($"SELECT * FROM registrations WHERE id = {registrationId} FOR UPDATE")
                .FirstOrDefaultAsync(cancellationToken);
        }

        private async Task<UserProjection?> GetProjectionAsync(string userId, CancellationToken cancellationToken)
        {
            return await db.UserProjections
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        }

        private async Task<IReadOnlyList<RegistrationDto>> MapWithProjectionsAsync(
            List<Registration> registrations,
            CancellationToken cancellationToken)
        {
            var userIds = registrations.Select(r => r.UserId).Distinct().ToList();
            var projections = await db.UserProjections
                .AsNoTracking()
                .Where(p => userIds.Contains(p.UserId))
                .ToListAsync(cancellationToken);

            var map = projections.ToDictionary(p => p.UserId);
            return registrations.Select(r => ToDto(r, map.GetValueOrDefault(r.UserId))).ToList();
        }

        private static RegistrationDto ToDto(Registration registration, UserProjection? projection) => new()
        {
            Id = registration.Id,
            EventId = registration.EventId,
            UserId = registration.UserId,
            Role = registration.Role,
            Status = registration.Status,
            CreatedAt = registration.CreatedAt,
            UpdatedAt = registration.UpdatedAt,
            FullName = projection?.FullName,
            Email = projection?.Email
        };

        private async Task PublishCreatedAsync(
            Registration registration,
            EventModel ev,
            UserProjection? projection,
            CancellationToken cancellationToken)
        {
            await PublishAsync(
                new RegistrationCreated(
                    registration.Id,
                    registration.EventId,
                    ev.Title,
                    ev.StartAt,
                    registration.UserId,
                    registration.Role.ToString().ToLowerInvariant(),
                    registration.Status.ToString().ToLowerInvariant(),
                    projection?.Email ?? "",
                    projection?.FullName ?? ""),
                "RegistrationCreated",
                registration.Id,
                cancellationToken);
        }

        private async Task PublishStatusChangedAsync(
            Registration registration,
            EventModel ev,
            UserProjection? projection,
            CancellationToken cancellationToken)
        {
            await PublishAsync(
                new RegistrationStatusChanged(
                    registration.Id,
                    registration.EventId,
                    ev.Title,
                    ev.StartAt,
                    registration.UserId,
                    registration.Role.ToString().ToLowerInvariant(),
                    registration.Status.ToString().ToLowerInvariant(),
                    projection?.Email ?? "",
                    projection?.FullName ?? ""),
                "RegistrationStatusChanged",
                registration.Id,
                cancellationToken);
        }

        private async Task PublishAsync<T>(
            T message,
            string messageName,
            string registrationId,
            CancellationToken cancellationToken) where T : class
        {
            try
            {
                await publishEndpoint.Publish(message, cancellationToken);
                logger.LogInformation("Published {Message} for registration {RegistrationId}", messageName, registrationId);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to publish {Message} for registration {RegistrationId}", messageName, registrationId);
            }
        }

        private static bool IsDuplicateRegistration(DbUpdateException ex)
        {
            return ex.InnerException is PostgresException pg
                   && pg.SqlState == PostgresErrorCodes.UniqueViolation
                   && pg.ConstraintName is not null
                   && pg.ConstraintName.Contains("ux_registrations_event_id_user_id_active", StringComparison.OrdinalIgnoreCase);
        }
    }
}