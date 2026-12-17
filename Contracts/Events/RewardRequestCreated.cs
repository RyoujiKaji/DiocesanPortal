namespace Contracts.Events
{
    public record RewardRequestCreated(
        string RewardRequestId,
        string UserId,
        string RewardTitle,
        int CostPoints,
        string RecipientEmail,
        string RecipientFullName);
}
