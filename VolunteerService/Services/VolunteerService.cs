using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using global::Contracts.Events;
using MassTransit;
using VolunteerService.Common;
using VolunteerService.Contracts.Requests;
using VolunteerService.Contracts.Responses;
using VolunteerService.Data.Models;
using VolunteerService.Data.Repositories;

namespace VolunteerService.Services
{
    public interface IVolunteerService
    {
        Task<VolunteerBalanceDto> GetOrCreateProfileAsync(string userId,
            CancellationToken cancellationToken = default);

        Task<VolunteerBalanceDto> GetBalanceAsync(string userId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<VolunteerBalanceDto>> GetBalancesAsync(IEnumerable<string> userIds,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<HourTransactionDto>> GetTransactionsAsync(string userId,
            CancellationToken cancellationToken = default);

        Task<HourTransactionDto> AccrueAsync(string staffUserId, AccrueRequest request,
            CancellationToken cancellationToken = default);

        Task<RewardRequestDto> CreateRewardRequestAsync(string userId, string rewardId,
            string recipientEmail, string recipientName,
            CancellationToken cancellationToken = default);

        Task<RewardRequestDto> ApproveRewardRequestAsync(string id,
            CancellationToken cancellationToken = default);

        Task<RewardRequestDto> RejectRewardRequestAsync(string id,
            CancellationToken cancellationToken = default);

        Task<RewardRequestDto> FulfillRewardRequestAsync(string id,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<RewardRequestDto>> GetRewardRequestsByUserAsync(string userId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<RewardRequestDto>> GetAllRewardRequestsAsync(
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<RewardDto>> GetRewardsAsync(CancellationToken cancellationToken = default);
    }

    public class VolunteerService : IVolunteerService
    {
        private readonly IVolunteerProfileRepository _profileRepository;
        private readonly IRewardRepository _rewardRepository;
        private readonly IRewardRequestRepository _requestRepository;
        private readonly IUserProjectionRepository _userProjectionRepository;
        private readonly IHourTransactionRepository _transactionRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPublishEndpoint? _publishEndpoint;

        public VolunteerService(
            IVolunteerProfileRepository profileRepository,
            IRewardRepository rewardRepository,
            IRewardRequestRepository requestRepository,
            IUserProjectionRepository userProjectionRepository,
            IHourTransactionRepository transactionRepository,
            IUnitOfWork unitOfWork,
            IPublishEndpoint? publishEndpoint = null)
        {
            _profileRepository = profileRepository;
            _rewardRepository = rewardRepository;
            _requestRepository = requestRepository;
            _userProjectionRepository = userProjectionRepository;
            _transactionRepository = transactionRepository;
            _unitOfWork = unitOfWork;
            _publishEndpoint = publishEndpoint;
        }

        public async Task<VolunteerBalanceDto> GetOrCreateProfileAsync(string userId,
            CancellationToken cancellationToken = default)
        {
            var profile = await _profileRepository.GetByUserIdAsync(userId, cancellationToken);
            if (profile == null)
            {
                profile = new VolunteerProfile
                {
                    UserId = userId,
                    TotalHours = 0,
                    PointsBalance = 0,
                    UpdatedAt = DateTimeOffset.UtcNow
                };
                _profileRepository.AddAsync(profile, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }

            return MapBalanceDto(profile);
        }

        public async Task<VolunteerBalanceDto> GetBalanceAsync(string userId,
            CancellationToken cancellationToken = default)
        {
            return await GetOrCreateProfileAsync(userId, cancellationToken);
        }

        public async Task<IReadOnlyList<VolunteerBalanceDto>> GetBalancesAsync(IEnumerable<string> userIds,
            CancellationToken cancellationToken = default)
        {
            var profiles = await _profileRepository.GetByUserIdsAsync(userIds, cancellationToken);
            return profiles.Select(MapBalanceDto).ToList();
        }

        public async Task<IReadOnlyList<HourTransactionDto>> GetTransactionsAsync(string userId,
            CancellationToken cancellationToken = default)
        {
            var transactions = await _transactionRepository.GetByUserIdAsync(userId, cancellationToken);
            return transactions.Select(MapTransactionDto).ToList();
        }

        public async Task<HourTransactionDto> AccrueAsync(string staffUserId, AccrueRequest request,
            CancellationToken cancellationToken = default)
        {
            if (request.Hours < 0 || request.Hours > 24)
            {
                throw new AppException(400, "VALIDATION_ERROR", "Часы должны быть в диапазоне 0–24");
            }

            var profile = await _profileRepository.GetByUserIdAsync(request.UserId, cancellationToken);
            if (profile == null)
            {
                throw new AppException(404, "NOT_FOUND", "Волонтёрский профиль не найден");
            }

            await _unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                profile = await _profileRepository.GetByUserIdForUpdateAsync(request.UserId, cancellationToken)
                    ?? throw new AppException(404, "NOT_FOUND", "Волонтёрский профиль не найден");

                var transaction = new HourTransaction
                {
                    Id = Guid.NewGuid().ToString(),
                    UserId = request.UserId,
                    EventId = request.EventId,
                    Type = TransactionType.Accrual,
                    Hours = request.Hours,
                    Points = request.Points,
                    Note = request.Note,
                    RelatedRewardRequestId = null,
                    CreatedAt = DateTimeOffset.UtcNow
                };

                _transactionRepository.AddAsync(transaction, cancellationToken);

                profile.TotalHours += request.Hours;
                profile.PointsBalance += request.Points;
                profile.UpdatedAt = DateTimeOffset.UtcNow;
                _profileRepository.UpdateAsync(profile, cancellationToken);

                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitTransactionAsync(cancellationToken);

                return MapTransactionDto(transaction);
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

        public async Task<RewardRequestDto> CreateRewardRequestAsync(string userId, string rewardId,
            string recipientEmail, string recipientName,
            CancellationToken cancellationToken = default)
        {
            var reward = await _rewardRepository.GetByIdAsync(rewardId, cancellationToken);
            if (reward == null)
            {
                throw new AppException(404, "NOT_FOUND", "Награда не найдена");
            }

            if (!reward.Available)
            {
                throw new AppException(409, "REWARD_UNAVAILABLE", "Награда недоступна для обмена");
            }

            await _unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var profile = await _profileRepository.GetByUserIdForUpdateAsync(userId, cancellationToken);
                if (profile == null || profile.PointsBalance < reward.CostPoints)
                {
                    await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                    throw new AppException(409, "INSUFFICIENT_BALANCE", "Недостаточно баллов для обмена");
                }

                var requestId = Guid.NewGuid().ToString();
                var now = DateTimeOffset.UtcNow;

                profile.PointsBalance -= reward.CostPoints;
                profile.UpdatedAt = now;
                _profileRepository.UpdateAsync(profile, cancellationToken);

                var ledger = new HourTransaction
                {
                    Id = Guid.NewGuid().ToString(),
                    UserId = userId,
                    EventId = null,
                    Type = TransactionType.Redemption,
                    Hours = 0,
                    Points = -reward.CostPoints,
                    Note = $"Обмен: {reward.Title}",
                    RelatedRewardRequestId = requestId,
                    CreatedAt = now
                };
                _transactionRepository.AddAsync(ledger, cancellationToken);

                var request = new RewardRequest
                {
                    Id = requestId,
                    UserId = userId,
                    RewardId = rewardId,
                    CostPoints = reward.CostPoints,
                    Status = RewardRequestStatus.Pending,
                    RecipientEmail = recipientEmail,
                    RecipientName = recipientName,
                    CreatedAt = now,
                    UpdatedAt = now
                };
                _requestRepository.AddAsync(request, cancellationToken);

                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitTransactionAsync(cancellationToken);

                await PublishRewardRequestCreated(request, reward, cancellationToken);

                return MapRequestDto(request);
            }
            catch (AppException)
            {
                throw;
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                throw;
            }
        }

        public async Task<RewardRequestDto> ApproveRewardRequestAsync(string id,
            CancellationToken cancellationToken = default)
        {
            var request = await _requestRepository.GetByIdAsync(id, cancellationToken);
            if (request == null)
            {
                throw new AppException(404, "NOT_FOUND", "Заявка на обмен не найдена");
            }

            if (request.Status != RewardRequestStatus.Pending)
            {
                return MapRequestDto(request);
            }

            request.Status = RewardRequestStatus.Approved;
            request.UpdatedAt = DateTimeOffset.UtcNow;
            _requestRepository.UpdateAsync(request, cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await PublishRewardRequestStatusChanged(request, cancellationToken);

            return MapRequestDto(request);
        }

        public async Task<RewardRequestDto> RejectRewardRequestAsync(string id,
            CancellationToken cancellationToken = default)
        {
            var request = await _requestRepository.GetByIdAsync(id, cancellationToken);
            if (request == null)
            {
                throw new AppException(404, "NOT_FOUND", "Заявка на обмен не найдена");
            }

            if (request.Status == RewardRequestStatus.Rejected)
            {
                return MapRequestDto(request);
            }

            if (request.Status != RewardRequestStatus.Pending &&
                request.Status != RewardRequestStatus.Approved)
            {
                throw new AppException(409, "INVALID_STATUS", "Заявку можно отклонить только из статусов pending или approved");
            }

            await _unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                request.Status = RewardRequestStatus.Rejected;
                request.UpdatedAt = DateTimeOffset.UtcNow;
                _requestRepository.UpdateAsync(request, cancellationToken);

                var profile = await _profileRepository.GetByUserIdForUpdateAsync(request.UserId, cancellationToken)
                    ?? throw new AppException(404, "NOT_FOUND", "Волонтёрский профиль не найден");

                profile.PointsBalance += request.CostPoints;
                profile.UpdatedAt = DateTimeOffset.UtcNow;
                _profileRepository.UpdateAsync(profile, cancellationToken);

                var ledger = new HourTransaction
                {
                    Id = Guid.NewGuid().ToString(),
                    UserId = request.UserId,
                    EventId = null,
                    Type = TransactionType.Redemption,
                    Hours = 0,
                    Points = request.CostPoints,
                    Note = "возврат",
                    RelatedRewardRequestId = request.Id,
                    CreatedAt = DateTimeOffset.UtcNow
                };
                _transactionRepository.AddAsync(ledger, cancellationToken);

                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitTransactionAsync(cancellationToken);

                await PublishRewardRequestStatusChanged(request, cancellationToken);

                return MapRequestDto(request);
            }
            catch (AppException)
            {
                throw;
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                throw;
            }
        }

        public async Task<RewardRequestDto> FulfillRewardRequestAsync(string id,
            CancellationToken cancellationToken = default)
        {
            var request = await _requestRepository.GetByIdAsync(id, cancellationToken);
            if (request == null)
            {
                throw new AppException(404, "NOT_FOUND", "Заявку на обмен не найдена");
            }

            if (request.Status != RewardRequestStatus.Approved)
            {
                throw new AppException(409, "INVALID_STATUS", "Выполнять можно только заявку со статусом approved");
            }

            request.Status = RewardRequestStatus.Fulfilled;
            request.UpdatedAt = DateTimeOffset.UtcNow;
            _requestRepository.UpdateAsync(request, cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await PublishRewardRequestStatusChanged(request, cancellationToken);

            return MapRequestDto(request);
        }

        public async Task<IReadOnlyList<RewardRequestDto>> GetRewardRequestsByUserAsync(string userId,
            CancellationToken cancellationToken = default)
        {
            var requests = await _requestRepository.GetByUserIdAsync(userId, cancellationToken);
            return await MapRequestsAsync(requests, cancellationToken);
        }

        public async Task<IReadOnlyList<RewardRequestDto>> GetAllRewardRequestsAsync(
            CancellationToken cancellationToken = default)
        {
            var requests = await _requestRepository.GetAllAsync(cancellationToken);
            return await MapRequestsAsync(requests, cancellationToken);
        }

        public async Task<IReadOnlyList<RewardDto>> GetRewardsAsync(CancellationToken cancellationToken = default)
        {
            var rewards = await _rewardRepository.GetAllAsync(cancellationToken);
            return rewards.Select(MapRewardDto).ToList();
        }

        private static VolunteerBalanceDto MapBalanceDto(VolunteerProfile profile) => new()
        {
            UserId = profile.UserId,
            VolunteerHours = profile.TotalHours,
            Points = profile.PointsBalance
        };

        private static HourTransactionDto MapTransactionDto(HourTransaction tx) => new()
        {
            Id = tx.Id,
            UserId = tx.UserId,
            EventId = tx.EventId,
            Hours = tx.Hours,
            Points = tx.Points,
            Type = tx.Type.ToString().ToLowerInvariant(),
            Note = tx.Note,
            CreatedAt = tx.CreatedAt
        };

        private async Task<IReadOnlyList<RewardRequestDto>> MapRequestsAsync(
            IReadOnlyList<RewardRequest> requests,
            CancellationToken cancellationToken)
        {
            var userIds = requests.Select(r => r.UserId).Distinct().ToList();
            var projections = await _userProjectionRepository.GetByUserIdsAsync(userIds, cancellationToken);
            var map = projections.ToDictionary(p => p.UserId);
            return requests.Select(r => MapRequestDto(r, map.GetValueOrDefault(r.UserId))).ToList();
        }

        private static RewardRequestDto MapRequestDto(RewardRequest r) => MapRequestDto(r, null);

        private static RewardRequestDto MapRequestDto(RewardRequest r, UserProjection? projection) => new()
        {
            Id = r.Id,
            UserId = r.UserId,
            RewardId = r.RewardId,
            CostPoints = r.CostPoints,
            Status = r.Status.ToString().ToLowerInvariant(),
            CreatedAt = r.CreatedAt,
            UpdatedAt = r.UpdatedAt,
            UserName = projection?.FullName ?? r.RecipientName,
            UserEmail = projection?.Email ?? r.RecipientEmail
        };

        private static RewardDto MapRewardDto(Reward r) => new()
        {
            Id = r.Id,
            Title = r.Title,
            Description = r.Description,
            CostPoints = r.CostPoints,
            Image = r.ImageUrl,
            Available = r.Available
        };

        private async Task PublishRewardRequestCreated(RewardRequest request, Reward reward,
            CancellationToken cancellationToken)
        {
            if (_publishEndpoint == null) return;
            try
            {
                await _publishEndpoint.Publish(new RewardRequestCreated(
                    request.Id,
                    request.UserId,
                    reward.Title,
                    request.CostPoints,
                    request.RecipientEmail,
                    request.RecipientName), cancellationToken);
            }
            catch
            {
                // Событие может потеряться при недоступности брокера — только логируется (план)
            }
        }

        private async Task PublishRewardRequestStatusChanged(RewardRequest request,
            CancellationToken cancellationToken)
        {
            if (_publishEndpoint == null) return;
            try
            {
                await _publishEndpoint.Publish(new RewardRequestStatusChanged(
                    request.Id,
                    request.UserId,
                    request.Reward.Title ?? string.Empty,
                    request.CostPoints,
                    request.RecipientEmail,
                    request.RecipientName,
                    request.Status.ToString().ToLowerInvariant()), cancellationToken);
            }
            catch
            {
            }
        }
    }
}
