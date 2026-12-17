namespace VolunteerService.Services
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Security.Cryptography;
    using Microsoft.Extensions.Configuration;
    using Microsoft.IdentityModel.Tokens;

    public class JwtKeyProvider
    {
        private readonly RsaSecurityKey _validationKey;

        public JwtKeyProvider(IConfiguration configuration)
        {
            var publicKeyPem = configuration["Jwt:PublicKey"];
            var publicKeyPath = configuration["Jwt:PublicKeyPath"];

            string? pemContent = null;

            if (!string.IsNullOrEmpty(publicKeyPath))
            {
                pemContent = File.ReadAllText(publicKeyPath);
            }
            else if (!string.IsNullOrEmpty(publicKeyPem))
            {
                pemContent = publicKeyPem.Replace("\\n", "\n");
            }

            if (string.IsNullOrWhiteSpace(pemContent))
            {
                var localPaths = new[]
                {
                    Path.Combine(Directory.GetCurrentDirectory(), "jwt_public_dev.pem"),
                    Path.Combine(Directory.GetCurrentDirectory(), "..", "jwt_public_dev.pem"),
                    "jwt_public_dev.pem",
                };
                foreach (var path in localPaths)
                {
                    try
                    {
                        if (File.Exists(path))
                        {
                            pemContent = File.ReadAllText(path);
                            break;
                        }
                    }
                    catch { }
                }
            }

            if (string.IsNullOrWhiteSpace(pemContent))
            {
                throw new InvalidOperationException(
                    "Jwt:PublicKey or Jwt:PublicKeyPath not configured. " +
                    "Set Jwt__PublicKey environment variable or Jwt__PublicKeyPath.");
            }

            var normalized = pemContent
                .Replace("\\r\\n", "\r\n")
                .Replace("\\n", "\n")
                .Replace("\\r", "\r")
                .Trim();

            var rsa = RSA.Create();
            try
            {
                rsa.ImportFromPem(normalized);
            }
            catch
            {
                var lines = normalized.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                var bodyLines = lines.Where(l => !l.TrimStart().StartsWith("-----")).ToArray();
                var body = string.Concat(bodyLines);
                var reconstructed = $"-----BEGIN PUBLIC KEY-----\n{body}\n-----END PUBLIC KEY-----";
                rsa.ImportFromPem(reconstructed);
            }

            _validationKey = new RsaSecurityKey(rsa);
        }

        public RsaSecurityKey ValidationKey => _validationKey;
    }
}
