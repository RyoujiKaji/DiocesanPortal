using System;
using System.IO;
using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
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
                // Replace escaped \n (from env vars / .env files) with real newlines
                pemContent = privateKeyPem.Replace("\\n", "\n");
            }
            else
            {
                throw new InvalidOperationException(
                    "Jwt:PrivateKey or Jwt:PrivateKeyPath not configured. " +
                    "Set Jwt__PrivateKey environment variable or Jwt__PrivateKeyPath.");
            }

            var rsa = RSA.Create();
            rsa.ImportFromPem(pemContent);
            _signingKey = new RsaSecurityKey(rsa);
        }

        public RsaSecurityKey SigningKey => _signingKey;
    }
}
