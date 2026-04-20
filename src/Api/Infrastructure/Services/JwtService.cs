using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AuthService.Api.Configurations;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace AuthService.Api.Infrastructure.Services;

public interface IJwtService
{
    string GenerateToken(Guid userId, DateTime generatedAt);
    DateTime GetTokenExpiredAt(DateTime generatedAt);
    Guid? GetUserIdByToken(string token);
}

public class JwtService : IJwtService
{
    private readonly AppConfiguration _appConfiguration;

    public JwtService(IOptions<AppConfiguration> appConfiguration)
    {
        _appConfiguration = appConfiguration.Value;
    }

    public string GenerateToken(Guid userId, DateTime generatedAt)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_appConfiguration.Jwt.SecretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _appConfiguration.Jwt.Issuer,
            audience: _appConfiguration.Jwt.Audience,
            claims: claims,
            expires: generatedAt.AddMinutes(_appConfiguration.Jwt.ExpiryInMinutes),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public DateTime GetTokenExpiredAt(DateTime generatedAt)
    {
        return generatedAt.AddMinutes(_appConfiguration.Jwt.ExpiryInMinutes);
    }

    public Guid? GetUserIdByToken(string token)
    {
        var tokenHandler = new JwtSecurityTokenHandler();

        var parameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = _appConfiguration.Jwt.Issuer,
            ValidAudience = _appConfiguration.Jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_appConfiguration.Jwt.SecretKey))
        };

        try
        {
            var principal = tokenHandler.ValidateToken(token, parameters, out _);

            // Get claim sub
            var userIdClaim = principal.FindFirst(JwtRegisteredClaimNames.Sub)
                ?? principal.FindFirst(ClaimTypes.NameIdentifier);

            if (userIdClaim != null && Guid.TryParse(userIdClaim.Value, out var userId))
            {
                return userId;
            }

            return null;
        }
        catch
        {
            // Token invalid / expired
            return null;
        }
    }
}