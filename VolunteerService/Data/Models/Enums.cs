namespace VolunteerService.Data.Models
{
    public enum RewardRequestStatus
    {
        Pending,
        Approved,
        Rejected,
        Fulfilled
    }

    public enum TransactionType
    {
        Accrual,
        Redemption
    }
}
