namespace UserService.Data.Models
{
    public class ParticipantUser : BaseMemberUser
    {
        public ParticipantUser()
        {
            Role = RegisteredRole.Participant;
        }
    }
}
