using global::Contracts.Events;
using MassTransit;
using VolunteerService.Services.Interfaces;
using VolunteerService.Common;
using VolunteerService.Contracts.Requests;
using VolunteerService.Contracts.Responses;
using VolunteerService.Data.Models;
using VolunteerService.Repositories.Interfaces;

namespace VolunteerService.Services
{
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

        /// <summary>
        /// Возвращает профиль волонтeра пользователя или null, если не найден
        /// </summary>
        public async Task<VolunteerProfile?> GetProfileAsync(string userId,
            CancellationToken cancellationToken = default)
        {
            return await _profileRepository.GetByUserIdAsync(userId, cancellationToken);
        }

        /// <summary>
        /// Создаeт профиль волонтeра пользователя и возвращает его баланс
        /// </summary>
        public async Task<VolunteerBalanceDto> CreateProfileAsync(string userId,
            CancellationToken cancellationToken = default)
        {
            var profile = new VolunteerProfile
            {
                UserId = userId,
                TotalHours = 0,
                PointsBalance = 0,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            await _profileRepository.AddAsync(profile, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapBalanceDto(profile);
        }

        /// <summary>
        /// Возвращает баланс волонтeра пользователя (создаeт профиль при необходимости)
        /// </summary>
        public async Task<VolunteerBalanceDto> GetBalanceAsync(string userId,
            CancellationToken cancellationToken = default)
        {
            var profile = await GetProfileAsync(userId, cancellationToken);
            if (profile == null)
            {
                return await CreateProfileAsync(userId, cancellationToken);
            }

            return MapBalanceDto(profile);
        }

        /// <summary>
        /// Возвращает балансы для нескольких пользователей
        /// </summary>
        public async Task<IReadOnlyList<VolunteerBalanceDto>> GetBalancesAsync(IEnumerable<string> userIds,
            CancellationToken cancellationToken = default)
        {
            var profiles = await _profileRepository.GetByUserIdsAsync(userIds, cancellationToken);
            return profiles.Select(MapBalanceDto).ToList();
        }

        /// <summary>
        /// Возвращает транзакции часов пользователя
        /// </summary>
        public async Task<IReadOnlyList<HourTransactionDto>> GetTransactionsAsync(string userId,
            CancellationToken cancellationToken = default)
        {
            var transactions = await _transactionRepository.GetByUserIdAsync(userId, cancellationToken);
            return transactions.Select(MapTransactionDto).ToList();
        }

        /// <summary>
        /// Начисляет часы и баллы профилю волонтeра в рамках транзакции
        /// </summary>
        public async Task<HourTransactionDto> AccrueAsync(AccrueRequest request,
            CancellationToken cancellationToken = default)
        {
            // Проверяет диапазон ввода перед обращением к БД
            if (request.Hours < 0 || request.Hours > 24)
            {
                throw new AppException(400, "VALIDATION_ERROR", "Hours must be in range 0–24");
            }

            var profile = await _profileRepository.GetByUserIdAsync(request.UserId, cancellationToken);
            if (profile == null)
            {
                throw new AppException(404, "NOT_FOUND", "Volunteer profile not found");
            }

            await _unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                // Блокирует строку профиля для безопасности при параллельном обновлении
                profile = await _profileRepository.GetByUserIdForUpdateAsync(request.UserId, cancellationToken)
                    ?? throw new AppException(404, "NOT_FOUND", "Volunteer profile not found");

                var transaction = new HourTransaction
                {
                    UserId = request.UserId,
                    EventId = request.EventId,
                    Type = TransactionType.Accrual,
                    Hours = request.Hours,
                    Points = request.Points,
                    Note = request.Note,
                    RelatedRewardRequestId = null,
                    CreatedAt = DateTimeOffset.UtcNow
                };

                await _transactionRepository.AddAsync(transaction, cancellationToken);

                profile.TotalHours += request.Hours;
                profile.PointsBalance += request.Points;
                profile.UpdatedAt = DateTimeOffset.UtcNow;
                await _profileRepository.UpdateAsync(profile, cancellationToken);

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

        /// <summary>
        /// Создаeт заявку на обмен награды и списывает баллы с баланса волонтeра
        /// </summary>
        public async Task<RewardRequestDto> CreateRewardRequestAsync(string userId, string rewardId,
            string recipientEmail, string recipientName,
            CancellationToken cancellationToken = default)
        {
            var reward = await _rewardRepository.GetByIdAsync(rewardId, cancellationToken);
            if (reward == null)
            {
                throw new AppException(404, "NOT_FOUND", "Reward not found");
            }

            if (!reward.Available)
            {
                throw new AppException(409, "REWARD_UNAVAILABLE", "Reward is not available for exchange");
            }

            await _unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                // Блокирует строку профиля и проверяет достаточность баланса
                var profile = await _profileRepository.GetByUserIdForUpdateAsync(userId, cancellationToken);
                if (profile == null || profile.PointsBalance < reward.CostPoints)
                {
                    await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                    throw new AppException(409, "INSUFFICIENT_BALANCE", "Insufficient points for exchange");
                }

                var now = DateTimeOffset.UtcNow;

                profile.PointsBalance -= reward.CostPoints;
                profile.UpdatedAt = now;
                await _profileRepository.UpdateAsync(profile, cancellationToken);

                var ledger = new HourTransaction
                {
                    UserId = userId,
                    EventId = null,
                    Type = TransactionType.Redemption,
                    Hours = 0,
                    Points = -reward.CostPoints,
                    Note = $"Exchange: {reward.Title}",
                    CreatedAt = now
                };
                await _transactionRepository.AddAsync(ledger, cancellationToken);

                var request = new RewardRequest
                {
                    UserId = userId,
                    RewardId = rewardId,
                    CostPoints = reward.CostPoints,
                    Status = RewardRequestStatus.Pending,
                    RecipientEmail = recipientEmail,
                    RecipientName = recipientName,
                    CreatedAt = now,
                    UpdatedAt = now
                };
                await _requestRepository.AddAsync(request, cancellationToken);

                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitTransactionAsync(cancellationToken);

                // Публикует после коммита, чтобы событие уходило только при успехе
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

        /// <summary>
        /// Одобряет заявку на обмен награды со статусом pending
        /// </summary>
        public async Task<RewardRequestDto> ApproveRewardRequestAsync(string id,
            CancellationToken cancellationToken = default)
        {
            var request = await _requestRepository.GetByIdAsync(id, cancellationToken);
            if (request == null)
            {
                throw new AppException(404, "NOT_FOUND", "Request not found");
            }

            if (request.Status != RewardRequestStatus.Pending)
            {
                return MapRequestDto(request);
            }

            request.Status = RewardRequestStatus.Approved;
            request.UpdatedAt = DateTimeOffset.UtcNow;
            await _requestRepository.UpdateAsync(request, cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await PublishRewardRequestStatusChanged(request, cancellationToken);

            return MapRequestDto(request);
        }

        /// <summary>
        /// Отклоняет заявку на обмен награды со статусом pending или approved и возвращает баллы
        /// </summary>
        public async Task<RewardRequestDto> RejectRewardRequestAsync(string id,
            CancellationToken cancellationToken = default)
        {
            var request = await _requestRepository.GetByIdAsync(id, cancellationToken);
            if (request == null)
            {
                throw new AppException(404, "NOT_FOUND", "Reward exchange request not found");
            }

            if (request.Status == RewardRequestStatus.Rejected)
            {
                return MapRequestDto(request);
            }

            if (request.Status != RewardRequestStatus.Pending &&
                request.Status != RewardRequestStatus.Approved)
            {
                throw new AppException(409, "INVALID_STATUS", "Request can only be rejected from pending or approved statuses");
            }

            await _unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                request.Status = RewardRequestStatus.Rejected;
                request.UpdatedAt = DateTimeOffset.UtcNow;
                await _requestRepository.UpdateAsync(request, cancellationToken);

                // Блокирует строку профиля и возвращает потраченные баллы
                var profile = await _profileRepository.GetByUserIdForUpdateAsync(request.UserId, cancellationToken)
                    ?? throw new AppException(404, "NOT_FOUND", "Volunteer profile not found");

                profile.PointsBalance += request.CostPoints;
                profile.UpdatedAt = DateTimeOffset.UtcNow;
                await _profileRepository.UpdateAsync(profile, cancellationToken);

                var ledger = new HourTransaction
                {
                    UserId = request.UserId,
                    EventId = null,
                    Type = TransactionType.Redemption,
                    Hours = 0,
                    Points = request.CostPoints,
                    Note = "refund",
                    RelatedRewardRequestId = request.Id,
                    CreatedAt = DateTimeOffset.UtcNow
                };
                await _transactionRepository.AddAsync(ledger, cancellationToken);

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

        /// <summary>
        /// Помечает заявку на обмен награды со статусом approved как выполненную
        /// </summary>
        public async Task<RewardRequestDto> FulfillRewardRequestAsync(string id,
            CancellationToken cancellationToken = default)
        {
            var request = await _requestRepository.GetByIdAsync(id, cancellationToken);
            if (request == null)
            {
                throw new AppException(404, "NOT_FOUND", "Reward exchange request not found");
            }

            if (request.Status != RewardRequestStatus.Approved)
            {
                throw new AppException(409, "INVALID_STATUS", "Only requests with approved status can be fulfilled");
            }

            request.Status = RewardRequestStatus.Fulfilled;
            request.UpdatedAt = DateTimeOffset.UtcNow;
            await _requestRepository.UpdateAsync(request, cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await PublishRewardRequestStatusChanged(request, cancellationToken);

            return MapRequestDto(request);
        }

        /// <summary>
        /// Возвращает все заявки на обмен награды пользователя
        /// </summary>
        public async Task<IReadOnlyList<RewardRequestDto>> GetRewardRequestsByUserAsync(string userId,
            CancellationToken cancellationToken = default)
        {
            var requests = await _requestRepository.GetByUserIdAsync(userId, cancellationToken);
            return await MapRequestsAsync(requests, cancellationToken);
        }

        /// <summary>
        /// Возвращает все заявки на обмен награды
        /// </summary>
        public async Task<IReadOnlyList<RewardRequestDto>> GetAllRewardRequestsAsync(
            CancellationToken cancellationToken = default)
        {
            var requests = await _requestRepository.GetAllAsync(cancellationToken);
            return await MapRequestsAsync(requests, cancellationToken);
        }

        /// <summary>
        /// Возвращает все доступные награды
        /// </summary>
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
