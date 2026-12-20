using MassTransit;
using UserService.Contracts.Requests;
using UserService.Contracts.Responses;
using UserService.Data.Models;
using Contracts.Events;
using UserService.Services.Interfaces;
using UserService.Repositories.Interfaces;
using UserService.Common;

namespace UserService.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<UserService> _logger;
        private readonly IPublishEndpoint? _publishEndpoint;

        public UserService(
            IUserRepository userRepository,
            IUnitOfWork unitOfWork,
            ILogger<UserService> logger,
            IPublishEndpoint? publishEndpoint = null)
        {
            _userRepository = userRepository;
            _unitOfWork = unitOfWork;
            _logger = logger;
            _publishEndpoint = publishEndpoint;
        }

        public async Task<UserDto> GetMeAsync(string userId, CancellationToken cancellationToken = default)
        {
            var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
            if (user == null)
            {
                throw new AppException(404, "NOT_FOUND", "User not found");
            }

            return MapToDto(user);
        }

        public async Task<UserDto> UpdateMeAsync(string userId, UpdateMeRequest request,
            CancellationToken cancellationToken = default)
        {
            var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
            if (user == null)
            {
                throw new AppException(404, "NOT_FOUND", "User not found");
            }

            ValidateUpdateFields(request, user.Role);

            if (request.FullName != null)
            {
                user.FullName = request.FullName.Trim();
            }

            if (request.BirthDate.HasValue)
            {
                user.BirthDate = request.BirthDate.Value;
            }

            if (request.Phone != null)
            {
                user.Phone = request.Phone;
            }

            if (request.VkId != null)
            {
                user.VkId = request.VkId;
            }

            if (user is BaseMemberUser member)
            {
                if (request.ParishOrSchool != null)
                {
                    member.ParishOrSchool = request.ParishOrSchool;
                }
            }

            if (user is VolunteerUser volunteer && request.DobroRuId != null)
            {
                volunteer.DobroRuId = request.DobroRuId;
            }

            user.UpdatedAt = DateTimeOffset.UtcNow;

            await _userRepository.UpdateAsync(user, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await PublishUserChangedAsync(user, cancellationToken);

            return MapToDto(user);
        }

        public async Task<UserDto> UpgradeToVolunteerAsync(string userId, UpgradeRequest? request,
            CancellationToken cancellationToken = default)
        {
            var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
            if (user == null)
            {
                throw new AppException(404, "NOT_FOUND", "User not found");
            }

            if (user is not ParticipantUser participant)
            {
                throw new AppException(403, "FORBIDDEN", "Only participants can be upgraded to volunteers");
            }

            var age = CalculateAge(participant.BirthDate);
            if (age < 12 || age > 100)
            {
                throw new AppException(400, "VALIDATION_ERROR", "Age must be between 12 and 100 years to upgrade to volunteer");
            }

            await _unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var upgraded = await _userRepository.UpgradeParticipantToVolunteerAsync(
                    userId,
                    request?.DobroRuId,
                    cancellationToken);

                if (request?.ParishOrSchool != null)
                {
                    upgraded.ParishOrSchool = request.ParishOrSchool;
                    await _userRepository.UpdateAsync(upgraded, cancellationToken);
                }

                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitTransactionAsync(cancellationToken);

                var refreshed = await _userRepository.GetByIdAsync(userId, cancellationToken)
                    ?? throw new AppException(404, "NOT_FOUND", "User not found after upgrade");

                await PublishUserChangedAsync(refreshed, cancellationToken);

                return MapToDto(refreshed);
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                throw;
            }
        }

        public async Task<IReadOnlyList<UserDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var users = await _userRepository.GetAllAsync(cancellationToken);
            return users.Select(MapToDto).ToList();
        }

        public async Task<IReadOnlyList<UserShortDto>> GetDisplayAsync(IEnumerable<string>? ids,
            CancellationToken cancellationToken = default)
        {
            if (ids == null)
            {
                return await _userRepository.GetDisplayAsync(cancellationToken);
            }

            var idsList = ids.Distinct().ToList();
            if (idsList.Count == 0)
            {
                return Array.Empty<UserShortDto>();
            }

            return await _userRepository.GetDisplayByIdsAsync(idsList, cancellationToken);
        }

        public async Task<UserDto> GetByIdAsync(string id, CancellationToken cancellationToken = default)
        {
            var user = await _userRepository.GetByIdAsync(id, cancellationToken);
            if (user == null)
            {
                throw new AppException(404, "NOT_FOUND", "User not found");
            }

            return MapToDto(user);
        }

        private static UserDto MapToDto(BaseUser user) => AuthService.MapToDto(user);

        private async Task PublishUserChangedAsync(BaseUser user, CancellationToken cancellationToken)
        {
            if (_publishEndpoint == null) return;

            try
            {
                await _publishEndpoint.Publish(new UserChanged(
                    user.Id,
                    user.FullName,
                    user.Email), cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to publish UserChanged event for user {UserId}", user.Id);
            }
        }

        public static void ValidateUpdateFields(UpdateMeRequest request, RegisteredRole role)
        {
            if (request.FullName != null)
            {
                var trimmed = request.FullName.Trim();
                if (trimmed.Length < 2)
                {
                    throw new AppException(400, "VALIDATION_ERROR", "Full name must be at least 2 characters");
                }

                var words = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (words.Length < 2)
                {
                    throw new AppException(400, "VALIDATION_ERROR", "Full name must contain at least 2 words");
                }

                if (trimmed.Length > 150)
                {
                    throw new AppException(400, "VALIDATION_ERROR", "Full name must not exceed 150 characters");
                }
            }

            if (request.Phone != null &&
                !System.Text.RegularExpressions.Regex.IsMatch(request.Phone, @"^\+7 \(\d{3}\) \d{3}-\d{2}-\d{2}$"))
            {
                throw new AppException(400, "VALIDATION_ERROR", "Phone must be in format +7 (XXX) XXX-XX-XX");
            }

            if (request.BirthDate.HasValue)
            {
                var age = CalculateAge(request.BirthDate.Value);
                var minAge = role == RegisteredRole.Volunteer ? 12 : 5;
                if (age < minAge || age > 100)
                {
                    throw new AppException(400, "VALIDATION_ERROR", $"Age must be between {minAge} and 100 years");
                }
            }
        }

        public static int CalculateAge(DateOnly birthDate)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var age = today.Year - birthDate.Year;
            if (birthDate > today.AddYears(-age))
            {
                age--;
            }

            return age;
        }
    }
}
