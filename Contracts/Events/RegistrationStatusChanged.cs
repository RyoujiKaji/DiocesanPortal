namespace Contracts.Events
{
    public record RegistrationStatusChanged(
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