using System;
using System.IO;
using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Gateway.Services
{
    public class JwtKeyProvider
    {
        private readonly RsaSecurityKey _validationKey;

        public JwtKeyProvider(IConfiguration configuration)
        {
            var publicKeyPem = configuration["Jwt:PublicKey"];
            var publicKeyPath = configuration["Jwt:PublicKeyPath"];

            string pemContent;
            if (!string.IsNullOrEmpty(publicKeyPath))
            {
                pemContent = File.ReadAllText(publicKeyPath);
            }
            else if (!string.IsNullOrEmpty(publicKeyPem))
            {
                // Replace escaped \n (from env vars / .env files) with real newlines
                pemContent = publicKeyPem.Replace("\\n", "\n");
            }
            else
            {
                throw new InvalidOperationException(
                    "Jwt:PublicKey or Jwt:PublicKeyPath not configured. " +
                    "Set Jwt__PublicKey environment variable or Jwt__PublicKeyPath.");
            }

            var rsa = RSA.Create();
            rsa.ImportFromPem(pemContent);
            _validationKey = new RsaSecurityKey(rsa);
        }

        public RsaSecurityKey ValidationKey => _validationKey;
    }
}
