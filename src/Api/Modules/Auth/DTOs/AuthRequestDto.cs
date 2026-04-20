namespace AuthService.Api.Modules.Auth.DTOs;

public class LoginRequestDto
{
    public string Email { get; set; } = null!;
    public string Password { get; set; } = null!;
}

public class VerifyEmailRequestDto
{
    public string Token { get; set; } = null!;
}

public class RegisterRequestDto
{
    public string Name { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string Password { get; set; } = null!;
    public string ConfirmPassword { get; set; } = null!;
}

public class RefreshTokenRequestDto
{
    public string Token { get; set; } = null!;
}

public class PasswordRecoveryRequestDto
{
    public string Email { get; set; } = null!;
}

public class ResetPasswordRequestDto
{
    public string Token { get; set; } = null!;
    public string NewPassword { get; set; } = null!;
    public string ConfirmNewPassword { get; set; } = null!;
}