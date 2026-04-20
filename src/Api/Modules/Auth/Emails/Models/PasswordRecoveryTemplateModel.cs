namespace AuthService.Api.Modules.Auth.Emails.Models;

public class PasswordRecoveryTemplateModel
{
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int ExpireMinutes { get; set; }
    public string RecoveryUrl { get; set; } = string.Empty;

}