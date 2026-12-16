namespace Contracts.Events
{
    public record RegistrationCreated(
        string RegistrationId,
        string EventId,
        string EventTitle,
        DateTimeOffset EventStartAt,
        string UserId,
        string Role,
        string Status,
        string RecipientEmail,
        string RecipientFullName);
}