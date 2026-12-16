using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using UserService.Common;
using UserService.Contracts.Requests;
using UserService.Contracts.Responses;
using UserService.Data.Models;
using UserService.Data.Repositories;
using UserService.Events;

namespace UserService.Services
{
    public class JwtSettings
    {
        public string Key { get; set; } = null!;
        public string Issuer { get; set; } = null!;
        public string Audience { get; set; } = null!;
    }

    public class AuthResult
    {
        public UserDto UserDto { get; set; } = null!;
        public string AccessToken { get; set; } = null!;
        public DateTimeOffset AccessTokenExpiresAt { get; set; }
        public string RefreshToken { get; set; } = null!;
    }

    public class AuthService : IAuthService
    {
        private const int RefreshTokenDays = 7;
        private const int AccessTokenMinutes = 15;

        private readonly IUserRepository _userRepository;
        private readonly IRefreshSessionRepository _refreshSessionRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPasswordHasher _passwordHasher;
        private readonly JwtSettings _jwtSettings;
        private readonly ILogger<AuthService> _logger;
        private readonly IPublishEndpoint? _publishEndpoint;

        public AuthService(
            IUserRepository userRepository,
            IRefreshSessionRepository refreshSessionRepository,
            IUnitOfWork unitOfWork,
            IPasswordHasher passwordHasher,
            IOptions<JwtSettings> jwtSettings,
            ILogger<AuthService> logger,
            IPublishEndpoint? publishEndpoint = null)
        {
            _userRepository = userRepository;
            _refreshSessionRepository = refreshSessionRepository;
            _unitOfWork = unitOfWork;
            _passwordHasher = passwordHasher;
            _jwtSettings = jwtSettings.Value;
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
                if (existingUser is BaseMemberUser member && member.Status == MemberStatus.BlockedDeleted)
                {
                    throw new AppException(409, "PROFILE_DELETED", "The user profile is deleted");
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

                await PublishUserChangedAsync(user, cancellationToken);

                var (accessToken, expiresAt) = GenerateAccessToken(user);

                return new AuthResult
                {
                    UserDto = MapToDto(user),
                    AccessToken = accessToken,
                    AccessTokenExpiresAt = expiresAt,
                    RefreshToken = refreshToken,
                };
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

            var (accessToken, expiresAt) = GenerateAccessToken(user);

            return new AuthResult
            {
                UserDto = MapToDto(user),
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

            var (accessToken, expiresAt) = GenerateAccessToken(session.User);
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

        private static void ValidateRegisterRequest(RegisterRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length < 2)
            {
                throw new AppException(400, "VALIDATION_ERROR", "Full name must be at least 2 characters");
            }

            var words = request.FullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length < 2)
            {
                throw new AppException(400, "VALIDATION_ERROR", "Full name must contain at least 2 words");
            }

            if (request.FullName.Trim().Length > 150)
            {
                throw new AppException(400, "VALIDATION_ERROR", "Full name must not exceed 150 characters");
            }

            if (!System.Text.RegularExpressions.Regex.IsMatch(request.Phone ?? "", @"^\+7 \(\d{3}\) \d{3}-\d{2}-\d{2}$"))
            {
                throw new AppException(400, "VALIDATION_ERROR", "Phone must be in format +7 (XXX) XXX-XX-XX");
            }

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

            var age = CalculateAge(request.BirthDate);
            var minAge = request.Role.Equals("volunteer", StringComparison.OrdinalIgnoreCase) ? 12 : 5;
            if (age < minAge || age > 100)
            {
                throw new AppException(400, "VALIDATION_ERROR", $"Age must be between {minAge} and 100 years");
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

        private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

        private static string GenerateRefreshToken()
        {
            var bytes = RandomNumberGenerator.GetBytes(32);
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

        private (string AccessToken, DateTimeOffset ExpiresAt) GenerateAccessToken(BaseUser user)
        {
            var key = Encoding.UTF8.GetBytes(_jwtSettings.Key);
            var signingCredentials = new Microsoft.IdentityModel.Tokens.SigningCredentials(
                new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(key),
                Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256Signature);

            var expiresAt = DateTimeOffset.UtcNow.AddMinutes(AccessTokenMinutes);

            var claims = new[]
            {
                new System.Security.Claims.Claim("sub", user.Id),
                new System.Security.Claims.Claim("role", user.Role.ToString().ToLowerInvariant()),
                new System.Security.Claims.Claim("email", user.Email),
                new System.Security.Claims.Claim("name", user.FullName),
            };

            var tokenDescriptor = new Microsoft.IdentityModel.Tokens.SecurityTokenDescriptor
            {
                Subject = new System.Security.Claims.ClaimsIdentity(claims),
                Expires = expiresAt.UtcDateTime,
                Issuer = _jwtSettings.Issuer,
                Audience = _jwtSettings.Audience,
                SigningCredentials = signingCredentials,
            };

            var tokenHandler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
            var token = tokenHandler.CreateToken(tokenDescriptor);

            return (tokenHandler.WriteToken(token), expiresAt);
        }

        public static UserDto MapToDto(BaseUser user)
        {
            var dto = new UserDto
            {
                Id = user.Id,
                Role = user.Role.ToString().ToLowerInvariant(),
                FullName = user.FullName,
                BirthDate = user.BirthDate,
                VkId = user.VkId,
                Phone = user.Phone,
                Email = user.Email,
                CreatedAt = user.CreatedAt,
                UpdatedAt = user.UpdatedAt,
            };

            if (user is BaseMemberUser member)
            {
                dto.ParishOrSchool = member.ParishOrSchool;
                dto.Status = member.Status.ToString().ToLowerInvariant();
            }

            if (user is VolunteerUser volunteer)
            {
                dto.DobroRuId = volunteer.DobroRuId;
            }

            if (user is StaffUser staff)
            {
                dto.Position = staff.Position switch
                {
                    StaffPosition.DepartmentSecretary => "Секретарь отдела",
                    StaffPosition.Employee => "Сотрудник",
                    StaffPosition.CoordinatorAssistant => "Помощник координатора",
                    StaffPosition.DivisionCoordinator => "Координатор подразделения",
                    _ => staff.Position.ToString(),
                };
                dto.AppointedAt = staff.AppointedAt;
                dto.Department = staff.Department;
            }

            return dto;
        }

        private async Task PublishUserChangedAsync(BaseUser user, CancellationToken cancellationToken)
        {
            if (_publishEndpoint == null) return;

            try
            {
                await _publishEndpoint.Publish(new UserChanged(
                    user.Id,
                    user.Role.ToString().ToLowerInvariant(),
                    user.FullName,
                    user.Email), cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to publish UserChanged event for user {UserId}", user.Id);
            }
        }
    }

    public class AppException : Exception
    {
        public int StatusCode { get; }
        public string Code { get; }

        public AppException(int statusCode, string code, string message) : base(message)
        {
            StatusCode = statusCode;
            Code = code;
        }
    }
}
