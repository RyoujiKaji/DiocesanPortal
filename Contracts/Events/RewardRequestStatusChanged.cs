namespace Contracts.Events
{
    public record RewardRequestStatusChanged(
        string RewardRequestId,
        string UserId,
        string RewardTitle,
        int CostPoints,
        string RecipientEmail,
        string RecipientFullName,
        string Status);
}
