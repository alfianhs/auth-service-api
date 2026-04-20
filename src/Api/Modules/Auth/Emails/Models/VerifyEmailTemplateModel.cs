namespace AuthService.Api.Modules.Auth.Emails.Models;

public class VerifyEmailTemplateModel
{
    public string UserName { get; set; } = string.Empty;
    public string VerificationUrl { get; set; } = string.Empty;

}