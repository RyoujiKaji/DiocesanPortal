using System;
using System.IO;
using System.Linq;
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

            string? pemContent = null;
            string? source = null;

            if (!string.IsNullOrEmpty(publicKeyPath))
            {
                pemContent = File.ReadAllText(publicKeyPath);
                source = $"path:{publicKeyPath}";
            }
            else if (!string.IsNullOrEmpty(publicKeyPem))
            {
                pemContent = publicKeyPem;
                source = "config:Jwt:PublicKey";
            }

            // Fallback for local development: try jwt_public_dev.pem in project root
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
                            source = $"file:{path}";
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

            // Normalize line endings: handle both literal \n (from env vars) and real newlines
            var normalized = pemContent
                .Replace("\\r\\n", "\r\n")
                .Replace("\\n", "\n")
                .Replace("\\r", "\r")
                .Trim();

            var rsa = RSA.Create();

            // Try importing as-is first
            try
            {
                rsa.ImportFromPem(normalized);
            }
            catch
            {
                // If config-based PEM fails, try reading from the local PEM file
                if (source != null && source.StartsWith("config:"))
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
                                var fileContent = File.ReadAllText(path);
                                var fileNormalized = fileContent
                                    .Replace("\\r\\n", "\r\n")
                                    .Replace("\\n", "\n")
                                    .Replace("\\r", "\r")
                                    .Trim();
                                rsa.ImportFromPem(fileNormalized);
                                source = $"file:{path}";
                                goto KeyLoaded;
                            }
                        }
                        catch { }
                    }
                }

                // If that fails, try extracting just the base64 body between PEM headers
                var lines = normalized.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                var bodyLines = lines.Where(l => !l.TrimStart().StartsWith("-----")).ToArray();
                var body = string.Concat(bodyLines);
                var reconstructed = $"-----BEGIN PUBLIC KEY-----\n{body}\n-----END PUBLIC KEY-----";
                rsa.ImportFromPem(reconstructed);
            }

            KeyLoaded:
            _validationKey = new RsaSecurityKey(rsa);
        }

        public RsaSecurityKey ValidationKey => _validationKey;
    }
}
