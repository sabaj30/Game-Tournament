using GameTournamentApplication.Services.AuthServices;
using GameTournamentDomain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace GameTournamentApplication.Services.JwtServices
{
    public class JwtService : IJwtService
    {
        private readonly IConfiguration _configuration;
        public JwtService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string GenerateToken(User user, CancellationToken cancellationToken, DateTime? expiresAt = null)
        {
            var claims = new List<Claim>
            {
                new Claim
                (
                    ClaimTypes.NameIdentifier,
                    user.Id.ToString()
                ),

                new Claim
                (
                    ClaimTypes.Name,
                    user.UserName
                ),

                new Claim
                (
                    ClaimTypes.Role,
                    user.Role.ToString()
                )
            };

            var key = _configuration["Jwt:Key"];

            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key!));

            var credentials = new SigningCredentials(securityKey,SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken
                (
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: expiresAt ?? GetAccessTokenExpiration(),
                signingCredentials: credentials
                );

            var tokenHandler = new JwtSecurityTokenHandler();

            var tokenString = tokenHandler.WriteToken(token);

            return tokenString;
        }

        public string GenerateRefreshToken()
        {
            return SecurityTokens.GenerateRefreshToken();
        }

        public DateTime GetAccessTokenExpiration()
        {
            var expireMinutes = int.Parse(_configuration["Jwt:ExpireMinutes"]!);
            return DateTime.UtcNow.AddMinutes(expireMinutes);
        }
    }
}
