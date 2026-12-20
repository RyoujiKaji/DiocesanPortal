using System.Security.Cryptography;
using System.Text;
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
    public class AuthService : IAuthService
    {
        private const int RefreshTokenDays = 7;

        private readonly IUserRepository _userRepository;
        private readonly IRefreshSessionRepository _refreshSessionRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPasswordHasher _passwordHasher;
        private readonly JwtTokenGenerator _jwtTokenGenerator;
        private readonly ILogger<AuthService> _logger;
        private readonly IPublishEndpoint? _publishEndpoint;

        public AuthService(
            IUserRepository userRepository,
            IRefreshSessionRepository refreshSessionRepository,
            IUnitOfWork unitOfWork,
            IPasswordHasher passwordHasher,
            JwtTokenGenerator jwtTokenGenerator,
            ILogger<AuthService> logger,
            IPublishEndpoint? publishEndpoint = null)
        {
            _userRepository = userRepository;
            _refreshSessionRepository = refreshSessionRepository;
            _unitOfWork = unitOfWork;
            _passwordHasher = passwordHasher;
            _jwtTokenGenerator = jwtTokenGenerator;
            _logger = logger;
            _publishEndpoint = publishEndpoint;
        }

        public async Task<AuthResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
        {
            ValidateRegisterRequest(request);

            var email = NormalizeEmail(request.Email);

            var existingUser = await _userRepository.GetByEmailAsync(email, cancellationToken);
            if (existingUser != null)
            {
                if (existingUser is BaseMemberUser member && member.Status != MemberStatus.Active)
                {
                    throw new AppException(409, "PROFILE_DELETED", "The user profile is deleted or blocked");
                }

                throw new AppException(409, "EMAIL_ALREADY_EXISTS", "A user with this email already exists");
            }

            await _unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                BaseUser user;
                if (request.Role.Equals("participant", StringComparison.OrdinalIgnoreCase))
                {
                    user = new ParticipantUser
                    {
                        FullName = request.FullName,
                        BirthDate = request.BirthDate,
                        Phone = request.Phone,
                        Email = email,
                        PasswordHash = _passwordHasher.Hash(request.Password),
                        ParishOrSchool = request.ParishOrSchool,
                        Status = MemberStatus.Active,
                    };
                }
                else if (request.Role.Equals("volunteer", StringComparison.OrdinalIgnoreCase))
                {
                    user = new VolunteerUser
                    {
                        FullName = request.FullName,
                        BirthDate = request.BirthDate,
                        Phone = request.Phone,
                        Email = email,
                        PasswordHash = _passwordHasher.Hash(request.Password),
                        ParishOrSchool = request.ParishOrSchool,
                        Status = MemberStatus.Active,
                        DobroRuId = request.DobroRuId,
                    };
                }
                else
                {
                    throw new AppException(400, "VALIDATION_ERROR", "Role must be 'participant' or 'volunteer'");
                }

                await _userRepository.AddAsync(user, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                var refreshToken = GenerateRefreshToken();
                var tokenHash = ComputeSha256Hash(refreshToken);
                var session = new RefreshSession
                {
                    UserId = user.Id,
                    TokenHash = tokenHash,
                    ExpiresAt = DateTimeOffset.UtcNow.AddDays(RefreshTokenDays),
                };
                await _refreshSessionRepository.AddAsync(session, cancellationToken);

                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitTransactionAsync(cancellationToken);

                await UserLogic.PublishUserChangedAsync(_publishEndpoint, _logger, user, cancellationToken);

                var (accessToken, expiresAt) = _jwtTokenGenerator.GenerateAccessToken(user);

                return new AuthResult
                {
                    UserDto = UserLogic.MapToDto(user),
                    AccessToken = accessToken,
                    AccessTokenExpiresAt = expiresAt,
                    RefreshToken = refreshToken,
                };
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                throw;
            }
        }

        private static void ValidateRegisterRequest(RegisterRequest request)
        {
            UserLogic.ValidateFullName(request.FullName);
            UserLogic.ValidatePhone(request.Phone);

            if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
            {
                throw new AppException(400, "VALIDATION_ERROR", "Password must be at least 8 characters");
            }

            if (string.IsNullOrWhiteSpace(request.Role) ||
                (!request.Role.Equals("participant", StringComparison.OrdinalIgnoreCase) &&
                 !request.Role.Equals("volunteer", StringComparison.OrdinalIgnoreCase)))
            {
                throw new AppException(400, "VALIDATION_ERROR", "Role must be 'participant' or 'volunteer'");
            }

            var role = request.Role.Equals("volunteer", StringComparison.OrdinalIgnoreCase)
                ? RegisteredRole.Volunteer
                : RegisteredRole.Participant;
            UserLogic.ValidateBirthDate(request.BirthDate, role);
        }

        private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

        private static string GenerateRefreshToken()
        {
            // Генерируем 32 криптографически стойких случайных байта (нельзя угадать закономерность генерации)
            var bytes = RandomNumberGenerator.GetBytes(32);

            // Кодируем байты в URL-безопасный Base64Url (43 символа)
            // убираем '=' в конце и заменяем '+' и '/' на '-' и '_', чтобы токен не ломался в URL, параметрах запроса, заголовках и куках
            return Convert.ToBase64String(bytes)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
        }

        private static string ComputeSha256Hash(string input)
        {
            var bytes = Encoding.UTF8.GetBytes(input);
            var hash = SHA256.HashData(bytes);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        public async Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
        {
            var email = NormalizeEmail(request.Email);

            var user = await _userRepository.GetByEmailAsync(email, cancellationToken);
            if (user == null || !_passwordHasher.Verify(user.PasswordHash, request.Password))
            {
                throw new AppException(401, "INVALID_CREDENTIALS", "Invalid email or password");
            }

            if (user is StaffUser staff && staff.Status == StaffStatus.Archived)
            {
                throw new AppException(403, "USER_ARCHIVED", "The user account is archived");
            }

            if (user is BaseMemberUser member && member.Status != MemberStatus.Active)
            {
                throw new AppException(403, "USER_BLOCKED_OR_DELETED", "The user account is blocked or deleted");
            }

            await _refreshSessionRepository.DeleteExpiredForUserAsync(user.Id, cancellationToken);

            var refreshToken = GenerateRefreshToken();
            var tokenHash = ComputeSha256Hash(refreshToken);
            var session = new RefreshSession
            {
                UserId = user.Id,
                TokenHash = tokenHash,
                ExpiresAt = DateTimeOffset.UtcNow.AddDays(RefreshTokenDays),
            };
            await _refreshSessionRepository.AddAsync(session, cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var (accessToken, expiresAt) = _jwtTokenGenerator.GenerateAccessToken(user);

            return new AuthResult
            {
                UserDto = UserLogic.MapToDto(user),
                AccessToken = accessToken,
                AccessTokenExpiresAt = expiresAt,
                RefreshToken = refreshToken,
            };
        }

        public async Task<(string AccessToken, DateTimeOffset ExpiresAt)> RefreshAsync(
            string? refreshToken,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                throw new AppException(401, "INVALID_CREDENTIALS", "Refresh token is required");
            }

            var tokenHash = ComputeSha256Hash(refreshToken);
            var session = await _refreshSessionRepository.GetActiveByTokenHashAsync(tokenHash, cancellationToken);

            if (session == null)
            {
                throw new AppException(401, "INVALID_CREDENTIALS", "Invalid or expired refresh token");
            }

            if (session.User is StaffUser staff && staff.Status == StaffStatus.Archived)
            {
                throw new AppException(403, "USER_ARCHIVED", "The user account is archived");
            }

            var (accessToken, expiresAt) = _jwtTokenGenerator.GenerateAccessToken(session.User);
            return (accessToken, expiresAt);
        }

        public async Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken = default)
        {
            if (!string.IsNullOrWhiteSpace(refreshToken))
            {
                var tokenHash = ComputeSha256Hash(refreshToken);
                var session = await _refreshSessionRepository.GetActiveByTokenHashAsync(tokenHash, cancellationToken);
                if (session != null)
                {
                    await _refreshSessionRepository.DeleteAsync(session, cancellationToken);
                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                }
            }
        }
    }
}
