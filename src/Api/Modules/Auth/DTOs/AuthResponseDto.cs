using UserDto = AuthService.Api.Modules.Users.DTOs;

namespace AuthService.Api.Modules.Auth.DTOs;

public class LoginResponseDto
{
    public string AccessToken { get; set; } = null!;
    public string RefreshToken { get; set; } = null!;
    public DateTime ExpiredAt { get; set; }
    public UserDto.DetailResponseDto User { get; set; } = new();
}