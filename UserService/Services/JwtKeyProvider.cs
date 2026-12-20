using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace UserService.Services
{
    public class JwtKeyProvider
    {
        private readonly RsaSecurityKey _signingKey;

        public JwtKeyProvider(IConfiguration configuration)
        {
            var privateKeyPath = configuration["Jwt:PrivateKeyPath"];

            string pemContent;
            if (!string.IsNullOrEmpty(privateKeyPath))
            {
                pemContent = File.ReadAllText(privateKeyPath);
            }
            else
            {
                throw new InvalidOperationException(
                    "Jwt:PrivateKeyPath not configured");
            }

            var rsa = RSA.Create();
            rsa.ImportFromPem(pemContent);
            _signingKey = new RsaSecurityKey(rsa);
        }

        public RsaSecurityKey SigningKey => _signingKey;
    }
}
