namespace AuthService.Api.Configurations;

public class AppConfiguration
{
    public ConnectionStringConfiguration ConnectionStrings { get; set; } = new();
    public JwtConfiguration Jwt { get; set; } = new();
    public RefreshTokenConfiguration RefreshToken { get; set; } = new();
    public string FrontEndUrl { get; set; } = "http://localhost:3000";
    public EmailSmtpConfiguration Email { get; set; } = new();
}

public class ConnectionStringConfiguration
{
    public string DefaultConnection { get; set; } = string.Empty;
}

public class JwtConfiguration
{
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
    public int ExpiryInMinutes { get; set; } = 60;
}

public class RefreshTokenConfiguration
{
    public string SecretKey { get; set; } = string.Empty;
    public int ExpiryInDays { get; set; } = 7;
}

public class EmailSmtpConfiguration
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; }
    public string From { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
