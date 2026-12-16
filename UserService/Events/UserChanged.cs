namespace UserService.Events
{
    public record UserChanged(string UserId, string Role, string FullName, string Email);
}
