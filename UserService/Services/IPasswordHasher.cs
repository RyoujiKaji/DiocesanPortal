namespace UserService.Services
{
    public interface IPasswordHasher
    {
        string Hash(string password);

        bool Verify(string phcHash, string password);
    }
}
