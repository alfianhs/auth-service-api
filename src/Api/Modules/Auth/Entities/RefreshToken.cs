using AuthService.Api.Common.Entities;
using AuthService.Api.Modules.Users.Entities;

namespace AuthService.Api.Modules.Auth.Entities;

public class RefreshToken : BaseEntity
{
    public Guid UserId { get; set; }

    public string Token { get; set; } = null!;

    public DateTime ExpiredAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    public string? ReplacedByToken { get; set; }
    public User User { get; set; } = null!;
}