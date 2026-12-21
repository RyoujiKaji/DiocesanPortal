using Contracts.Events;
using MassTransit;

namespace NotificationService.Services
{
    public static class UserLookup
    {
        public static async Task<UserShortProfile> ResolveAsync(
            IRequestClient<UserShortRequest> requestClient,
            string userId,
            CancellationToken cancellationToken)
        {
            var response = await requestClient.GetResponse<UserShortResponse>(
                new UserShortRequest(new[] { userId }),
                cancellationToken);

            var profile = response.Message.Users.FirstOrDefault(u => u.Id == userId)
                ?? throw new InvalidOperationException($"User {userId} not found");

            return profile;
        }
    }
}
