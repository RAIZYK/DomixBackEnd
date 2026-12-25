using IdentityService.Models;
using IdentityService.Services.Interfaces;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace IdentityService.Services
{
    public class TokenService : ITokenService
    {
        private readonly IConfiguration _configuration;

        public TokenService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public (string AccessToken, DateTime ExpiresAt) CreateAccessToken(ApplicationUser user, IList<string> roles)
        {
            var now = DateTime.UtcNow;
            var expiresAt = now.AddMinutes(_configuration.GetValue<int>("Jwt:AccessTokenMinutes"));
            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub,
                    user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email,
                    user.Email!),
                new Claim(JwtRegisteredClaimNames.Jti,
                    Guid.NewGuid().ToString()),
                new Claim("token_version",
                    GetTokenVersion(user))
            };
            foreach (var role in roles)
            {
                claims.Add(new Claim("role", role));
            }
            var secretKey = _configuration["Jwt:Key"] ?? throw new InvalidOperationException("Не налаштовано секретний ключ JWT.");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                notBefore: now,
                expires: expiresAt,
                signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
            );
            return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
        }

        public (string Token, RefreshToken Entity) CreateRefreshToken(Guid userId)
        {
            var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
            var now = DateTime.UtcNow;
            var refreshToken = new RefreshToken
            {
                UserId = userId,
                TokenHash = HashRefreshToken(token),
                CreatedAt = now,
                ExpiresAt = now.AddDays(_configuration.GetValue<int>("Jwt:RefreshTokenDays"))
            };
            return (token, refreshToken);
        }

        public string HashRefreshToken(string token)
        {
            return CalculateHash(token);
        }

        public string GetTokenVersion(ApplicationUser user)
        {
            return CalculateHash(user.SecurityStamp ?? throw new InvalidOperationException("Відсутня версія безпеки користувача."));
        }

        private static string CalculateHash(string value)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
        }
    }
}