namespace VolunteerService.Common
{
    using Microsoft.AspNetCore.Http;

    public static class HttpContextAuthExtensions
    {
        public static string GetUserId(this HttpContext context)
        {
            var userId = context.Request.Headers["X-User-Id"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new UnauthenticatedException("User is not authenticated");
            }

            return userId;
        }

        public static string? GetUserIdSafe(this HttpContext context)
        {
            return context.Request.Headers["X-User-Id"].FirstOrDefault();
        }

        public static string? GetRole(this HttpContext context)
        {
            return context.Request.Headers["X-Role"].FirstOrDefault();
        }

        public static string? GetClaim(this HttpContext context, string claimType)
        {
            return context.User?.Claims.FirstOrDefault(c => c.Type == claimType)?.Value;
        }

        public static bool IsStaff(this HttpContext context)
        {
            return string.Equals(context.GetRole(), "staff", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsVolunteer(this HttpContext context)
        {
            return string.Equals(context.GetRole(), "volunteer", StringComparison.OrdinalIgnoreCase);
        }
    }

    public class UnauthenticatedException : Exception
    {
        public UnauthenticatedException(string message) : base(message) { }
    }
}
