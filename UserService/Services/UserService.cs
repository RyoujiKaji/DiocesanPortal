using MassTransit;
using UserService.Contracts.Requests;
using UserService.Contracts.Responses;
using UserService.Data.Models;
using UserService.Data.Repositories;
using Contracts.Events;
using UserService.Services.Interfaces;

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

            AuthService.ValidateUpdateFields(request, user.Role);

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

            if (user is StaffUser)
            {
                throw new AppException(403, "FORBIDDEN", "Staff cannot be upgraded to volunteer");
            }

            if (user is VolunteerUser)
            {
                return MapToDto(user);
            }

            if (user is not ParticipantUser participant)
            {
                throw new AppException(400, "VALIDATION_ERROR", "Only participants can be upgraded to volunteers");
            }

            var age = AuthService.CalculateAge(participant.BirthDate);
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
            catch (AppException)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                throw;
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
    }
}
