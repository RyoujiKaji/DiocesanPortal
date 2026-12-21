using Contracts.Events;
using MassTransit;
using UserService.Services.Interfaces;

namespace UserService.Events
{
    public class UserShortRequestConsumer(
        IUserService userService,
        ILogger<UserShortRequestConsumer> logger) : IConsumer<UserShortRequest>
    {
        public async Task Consume(ConsumeContext<UserShortRequest> context)
        {
            var message = context.Message;

            var users = await userService.GetDisplayAsync(message.UserIds, context.CancellationToken);

            await context.RespondAsync(new UserShortResponse(
                users.Select(u => new UserShortProfile(u.Id, u.FullName, u.Email)).ToArray()));

            logger.LogInformation("Resolved {Count} user profiles for {RequestIds}", users.Count(), string.Join(",", message.UserIds));
        }
    }
}
