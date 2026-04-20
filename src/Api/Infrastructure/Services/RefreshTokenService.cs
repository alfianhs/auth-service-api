using System.Security.Cryptography;
using System.Text;
using AuthService.Api.Configurations;
using Microsoft.Extensions.Options;

namespace AuthService.Api.Infrastructure.Services;

public interface IRefreshTokenService
{
    (string, DateTime) GenerateRawTokenWithExpiry(DateTime? now = null);
    string HashToken(string rawToken);
}

public class RefreshTokenService : IRefreshTokenService
{
    private readonly byte[] _secretKey;
    private readonly int _expiryInDays;

    public RefreshTokenService(IOptions<AppConfiguration> appConfiguration)
    {
        _secretKey = Encoding.UTF8.GetBytes(appConfiguration.Value.RefreshToken.SecretKey);
        _expiryInDays = appConfiguration.Value.RefreshToken.ExpiryInDays;
    }
    public (string, DateTime) GenerateRawTokenWithExpiry(DateTime? now)
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var expiry = (now ?? DateTime.UtcNow).AddDays(_expiryInDays);
        return (token, expiry);
    }

    public string HashToken(string rawToken)
    {
        using var hmac = new HMACSHA256(_secretKey);
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToBase64String(hash);
    }
}