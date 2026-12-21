namespace Contracts.Events
{
    public record UserShortRequest(string[] UserIds);

    public record UserShortProfile(string Id, string FullName, string Email);

    public record UserShortResponse(UserShortProfile[] Users);
}
