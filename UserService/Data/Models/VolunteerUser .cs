namespace UserService.Data.Models
{
    public class VolunteerUser : BaseMemberUser
    {
        public VolunteerUser()
        {
            Role = RegisteredRole.Volunteer;
        }

        public string? DobroRuId { get; set; }
    }
}
