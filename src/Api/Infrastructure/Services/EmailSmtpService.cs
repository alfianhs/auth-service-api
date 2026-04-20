using AuthService.Api.Configurations;
using Microsoft.Extensions.Options;
using MimeKit;

namespace AuthService.Api.Infrastructure.Services;

public class EmailSmtpRequestDto
{
    public IEnumerable<string> To { get; set; } = [];
    public IEnumerable<string>? Cc { get; set; }
    public IEnumerable<string>? Bcc { get; set; }
    public string Subject { get; set; } = "";
    public string HtmlBody { get; set; } = "";
}

public interface IEmailSmtpService
{
    Task<MimeMessage> CreateEmailMessageAsync(EmailSmtpRequestDto request);
}

public class EmailSmtpService : IEmailSmtpService
{
    private readonly string _mailFrom;

    public EmailSmtpService(IOptions<AppConfiguration> appConfiguration, ILogger<EmailSmtpService> logger)
    {
        _mailFrom = appConfiguration.Value.Email.From;
    }

    public async Task<MimeMessage> CreateEmailMessageAsync(EmailSmtpRequestDto request)
    {
        var email = new MimeMessage();
        email.From.Add(new MailboxAddress("Authentication App", _mailFrom));
        email.Subject = request.Subject;

        foreach (var recipient in request.To)
        {
            email.To.Add(new MailboxAddress("", recipient));
        }

        if (request.Cc != null)
        {
            foreach (var cc in request.Cc)
            {
                email.Cc.Add(new MailboxAddress("", cc));
            }
        }

        if (request.Bcc != null)
        {
            foreach (var bcc in request.Bcc)
            {
                email.Bcc.Add(new MailboxAddress("", bcc));
            }
        }

        var builder = new BodyBuilder
        {
            HtmlBody = request.HtmlBody
        };
        email.Body = builder.ToMessageBody();

        return email;
    }
}