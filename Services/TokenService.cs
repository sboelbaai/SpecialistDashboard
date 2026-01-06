using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens; 
using System.IdentityModel.Tokens.Jwt;
using Server.Data;
using Server.Models;

namespace Server.Services
{
    public class TokenService
    {
        private readonly IConfiguration _config;
        private readonly AppDbContext _db;

        public TokenService(IConfiguration config, AppDbContext db)
        {
            _config = config;
            _db = db;
        }

        public string GenerateAccessToken(User user)
        {
            var jwtSection = _config.GetSection("Jwt");
            var key = jwtSection.GetValue<string>("Key") ?? throw new InvalidOperationException("JWT Key is missing in configuration");
            var issuer = jwtSection.GetValue<string>("Issuer");
            var audience = jwtSection.GetValue<string>("Audience");
            var expireMinutes = jwtSection.GetValue<int?>("ExpireMinutes") ?? 60;

            var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));

            // -------------------------------------------------------------
            // ✅ CRITICAL FIX: Use 'HmacSha256', NOT 'HmacSha256Signature'
            // -------------------------------------------------------------
            var creds = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new("UserId", user.UserId.ToString()),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
                new(ClaimTypes.Role, user.Role)
            };

            var now = DateTime.UtcNow;
            var jwt = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                notBefore: now,
                expires: now.AddMinutes(expireMinutes),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(jwt);
        }

        public string GenerateRefreshToken(int size = 64)
        {
            var randomBytes = new byte[size];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomBytes);
            return Convert.ToBase64String(randomBytes);
        }

        public async Task<RefreshToken> SaveRefreshTokenAsync(User user, string token, DateTime expiresAt)
        {
            var rt = new RefreshToken
            {
                Token = token,
                ExpiresAt = expiresAt,
                UserId = user.UserId
            };

            _db.RefreshTokens.Add(rt);
            await _db.SaveChangesAsync();
            return rt;
        }

        public async Task<RefreshToken?> GetRefreshTokenAsync(string token)
        {
            return await _db.RefreshTokens.Include(r => r.User)
                                            .FirstOrDefaultAsync(r => r.Token == token);
        }

        public async Task RevokeRefreshTokenAsync(RefreshToken token)
        {
            _db.RefreshTokens.Remove(token);
            await _db.SaveChangesAsync();
        }

        public DateTime GetRefreshTokenExpiry()
        {
            // default 7 days
            var days = _config.GetValue<int?>("Jwt:RefreshDays") ?? 7;
            return DateTime.UtcNow.AddDays(days);
        }
    }
}