using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using UserService.Data.Models;

namespace UserService.Services
{
    public class JwtTokenGenerator : IJwtTokenGenerator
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

        public (string AccessToken, DateTimeOffset ExpiresAt) GenerateAccessToken(BaseUser user)
        {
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
            var token = tokenHandler.CreateToken(tokenDescriptor);

            return (tokenHandler.WriteToken(token), expiresAt);
        }
    }
}
