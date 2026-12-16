namespace UserService.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Extensions.Configuration;
    using UserService.Data.Models;
    using UserService.Data.Repositories;

    public class UserSeeder : IUserSeeder
    {
        private readonly IUserRepository _userRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IConfiguration _configuration;

        public UserSeeder(
            IUserRepository userRepository,
            IUnitOfWork unitOfWork,
            IPasswordHasher passwordHasher,
            IConfiguration configuration)
        {
            _userRepository = userRepository;
            _unitOfWork = unitOfWork;
            _passwordHasher = passwordHasher;
            _configuration = configuration;
        }

        public async Task SeedAsync(CancellationToken cancellationToken = default)
        {
            await SeedParticipantAsync(cancellationToken);
            await SeedVolunteerAsync(cancellationToken);
            await SeedStaffAsync(cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        private async Task SeedParticipantAsync(CancellationToken cancellationToken)
        {
            var email = "participant@example.com";
            if (await _userRepository.EmailExistsAsync(email, cancellationToken))
            {
                return;
            }

            var password = GetPassword("SEED_PARTICIPANT_PASSWORD", "Seed:Users:ParticipantPassword");

            var user = new ParticipantUser
            {
                FullName = "Иван Участников",
                BirthDate = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-11)),
                Phone = "+7 (900) 000-00-01",
                Email = email.ToLowerInvariant().Trim(),
                PasswordHash = _passwordHasher.Hash(password),
                ParishOrSchool = "Воскресная школа при Храме Рождества",
                Status = MemberStatus.Active,
            };

            await _userRepository.AddAsync(user, cancellationToken);
        }

        private async Task SeedVolunteerAsync(CancellationToken cancellationToken)
        {
            var email = "volunteer@example.com";
            if (await _userRepository.EmailExistsAsync(email, cancellationToken))
            {
                return;
            }

            var password = GetPassword("SEED_VOLUNTEER_PASSWORD", "Seed:Users:VolunteerPassword");

            var user = new VolunteerUser
            {
                FullName = "Мария Волонтёр",
                BirthDate = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-16)),
                Phone = "+7 (900) 000-00-02",
                Email = email.ToLowerInvariant().Trim(),
                PasswordHash = _passwordHasher.Hash(password),
                ParishOrSchool = "Храм Покрова Пресвятой Богородицы",
                Status = MemberStatus.Active,
                DobroRuId = "1234567",
            };

            await _userRepository.AddAsync(user, cancellationToken);
        }

        private async Task SeedStaffAsync(CancellationToken cancellationToken)
        {
            var email = "staff@example.com";
            if (await _userRepository.EmailExistsAsync(email, cancellationToken))
            {
                return;
            }

            var password = GetPassword("SEED_STAFF_PASSWORD", "Seed:Users:StaffPassword");

            var user = new StaffUser
            {
                FullName = "Ольга Сотрудник",
                BirthDate = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-40)),
                VkId = "olga_staff",
                Phone = "+7 (900) 000-00-03",
                Email = email.ToLowerInvariant().Trim(),
                PasswordHash = _passwordHasher.Hash(password),
                Position = StaffPosition.DivisionCoordinator,
                AppointedAt = DateTimeOffset.UtcNow.AddYears(-2),
                Department = "За спасиБо",
                Status = StaffStatus.Active,
            };

            await _userRepository.AddAsync(user, cancellationToken);
        }

        private string GetPassword(string envVarName, string configKey)
        {
            var envValue = Environment.GetEnvironmentVariable(envVarName);
            if (!string.IsNullOrEmpty(envValue))
            {
                return envValue;
            }

            var configValue = _configuration[configKey];
            if (!string.IsNullOrEmpty(configValue))
            {
                return configValue;
            }

            throw new InvalidOperationException(
                $"Seed password not configured. Set environment variable '{envVarName}' or configuration key '{configKey}'.");
        }
    }
}
