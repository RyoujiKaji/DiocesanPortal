namespace Contracts.Events
{
    public record ReminderDue(
        string RegistrationId,
        string EventId,
        string EventTitle,
        DateTimeOffset EventStartAt,
        string UserId,
        string RecipientEmail,
        string RecipientFullName);
}