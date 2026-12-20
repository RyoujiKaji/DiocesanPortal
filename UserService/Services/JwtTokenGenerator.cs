using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using UserService.Data.Models;

namespace UserService.Services
{
    public class JwtTokenGenerator
    {
        private const int AccessTokenMinutes = 15;

        private readonly RsaSecurityKey _signingKey;

        private readonly string _issuer;
        private readonly string _audience;

        public JwtTokenGenerator(RsaSecurityKey signingKey, IOptions<JwtSettings> jwtSettings)
        {
            _signingKey = signingKey;
            var settings = jwtSettings.Value;
            _issuer = settings.Issuer;
            _audience = settings.Audience;
        }

        /// <summary>
        /// Формирует подписанный JWT для пользователя и возвращает готовую строку токена вместе с концом
        /// </summary>
        public (string AccessToken, DateTimeOffset ExpiresAt) GenerateAccessToken(BaseUser user)
        {
            // Связываем приватный ключ с алгоритмом RS256
            var signingCredentials = new SigningCredentials(
                _signingKey,
                SecurityAlgorithms.RsaSha256);

            var expiresAt = DateTimeOffset.UtcNow.AddMinutes(AccessTokenMinutes);

            var claims = new[]
            {
                new Claim("sub", user.Id),
                new Claim("role", user.Role.ToString().ToLowerInvariant()),
                new Claim("email", user.Email),
                new Claim("name", user.FullName),
            };

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = expiresAt.UtcDateTime,
                Issuer = _issuer,
                Audience = _audience,
                SigningCredentials = signingCredentials,
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            // Собирает токен и вычисляет подпись
            var token = tokenHandler.CreateToken(tokenDescriptor);

            // Сериализует токен в header.payload.signature в Base64Url
            return (tokenHandler.WriteToken(token), expiresAt);
        }
    }
}
