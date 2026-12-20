using UserService.Services.Interfaces;

namespace UserService.Services
{
    using Isopoh.Cryptography.Argon2;

    public class Argon2PasswordHasher : IPasswordHasher
    {
        public string Hash(string password)
        {
            return Argon2.Hash(password);
        }

        public bool Verify(string phcHash, string password)
        {
            return Argon2.Verify(phcHash, password);
        }
    }
}
