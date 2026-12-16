namespace UserService.Data.Models
{
    public enum MemberStatus
    {
        Active = 1,
        BlockedDeleted = 2,
        BlockedRemarks = 3
    }

    public abstract class BaseMemberUser : BaseUser
    {
        public string? ParishOrSchool { get; set; }
        public MemberStatus Status { get; set; } = MemberStatus.Active;
    }
}
