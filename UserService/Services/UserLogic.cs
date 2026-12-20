using System.Text.RegularExpressions;
using Contracts.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using UserService.Contracts.Responses;
using UserService.Data.Models;
using UserService.Common;

namespace UserService.Services
{
    public static class UserLogic
    {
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
                dto.Position = staff.Position;
                dto.AppointedAt = staff.AppointedAt;
                dto.Department = staff.Department;
            }

            return dto;
        }

        public static void ValidateFullName(string? fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName) || fullName.Trim().Length < 2)
            {
                throw new AppException(400, "VALIDATION_ERROR", "Full name must be at least 2 characters");
            }

            var trimmed = fullName.Trim();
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

        public static void ValidatePhone(string? phone)
        {
            if (!Regex.IsMatch(phone ?? "", @"^\+7 \(\d{3}\) \d{3}-\d{2}-\d{2}$"))
            {
                throw new AppException(400, "VALIDATION_ERROR", "Phone must be in format +7 (XXX) XXX-XX-XX");
            }
        }

        public static void ValidateBirthDate(DateOnly? birthDate, RegisteredRole role)
        {
            if (birthDate.HasValue)
            {
                var age = CalculateAge(birthDate.Value);
                var minAge = role == RegisteredRole.Volunteer ? 12 : 5;
                if (age < minAge || age > 100)
                {
                    throw new AppException(400, "VALIDATION_ERROR", $"Age must be between {minAge} and 100 years");
                }
            }
        }

        public static async Task PublishUserChangedAsync(
            IPublishEndpoint? publishEndpoint,
            ILogger logger,
            BaseUser user,
            CancellationToken cancellationToken)
        {
            if (publishEndpoint == null) return;

            try
            {
                await publishEndpoint.Publish(new UserChanged(
                    user.Id,
                    user.FullName,
                    user.Email), cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to publish UserChanged event for user {UserId}", user.Id);
            }
        }
    }
}