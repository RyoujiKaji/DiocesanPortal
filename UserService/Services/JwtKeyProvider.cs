using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace UserService.Services
{
    public class JwtKeyProvider
    {
        private readonly RsaSecurityKey _signingKey;

        public JwtKeyProvider(IConfiguration configuration)
        {
            var privateKeyPem = configuration["Jwt:PrivateKey"];
            var privateKeyPath = configuration["Jwt:PrivateKeyPath"];

            string pemContent;
            if (!string.IsNullOrEmpty(privateKeyPath))
            {
                pemContent = File.ReadAllText(privateKeyPath);
            }
            else if (!string.IsNullOrEmpty(privateKeyPem))
            {
                // меняет \n в виде 2 символов на реальныйы символ переноса строки
                pemContent = privateKeyPem.Replace("\\n", "\n");
            }
            else
            {
                throw new InvalidOperationException(
                    "Jwt:PrivateKey or Jwt:PrivateKeyPath not configured");
            }

            var rsa = RSA.Create();
            rsa.ImportFromPem(pemContent);
            _signingKey = new RsaSecurityKey(rsa);
        }

        public RsaSecurityKey SigningKey => _signingKey;
    }
}
