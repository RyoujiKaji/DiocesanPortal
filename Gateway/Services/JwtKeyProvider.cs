using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace Gateway.Services
{
    /// <summary>
    /// Загружает публичный RSA-ключ один раз при старте приложения и хранит его для проверки подписи токенов
    /// </summary>
    public class JwtKeyProvider
    {
        public RsaSecurityKey ValidationKey { get; }

        public JwtKeyProvider(IConfiguration configuration)
        {
            var publicKeyPath = configuration["Jwt:PublicKeyPath"];
            var pem = LoadPemContent(publicKeyPath).Trim();

            var rsa = RSA.Create();

            try
            {
                // pem хранит ключ в Base64, обёрнутом в -----BEGIN PUBLIC KEY----- ... -----END PUBLIC KEY-----
                rsa.ImportFromPem(pem);
            }
            catch (Exception ex) when (ex is ArgumentException or CryptographicException)
            {
                rsa.Dispose();
                throw new InvalidOperationException(
                    $"Failed to import public RSA key from PEM file '{publicKeyPath}'",
                    ex);
            }

            ValidationKey = new RsaSecurityKey(rsa);
        }

        private static string LoadPemContent(string? publicKeyPath)
        {
            if (string.IsNullOrWhiteSpace(publicKeyPath))
            {
                throw new InvalidOperationException(
                    "Jwt:PublicKeyPath is not configured");
            }

            if (!File.Exists(publicKeyPath))
            {
                throw new FileNotFoundException(
                    $"Public RSA key file was not found at '{publicKeyPath}'",
                    publicKeyPath);
            }

            string content;
            try
            {
                content = File.ReadAllText(publicKeyPath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new InvalidOperationException(
                    $"Failed to read public RSA key file '{publicKeyPath}'",
                    ex);
            }

            if (string.IsNullOrWhiteSpace(content))
            {
                throw new InvalidOperationException(
                    $"Public RSA key file '{publicKeyPath}' is empty");
            }

            return content;
        }
    }
}
