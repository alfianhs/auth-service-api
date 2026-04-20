using AuthService.Api.Configurations;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;

namespace AuthService.Api.Infrastructure.Services;

public class EmailJobWorkerService : BackgroundService
{
    private readonly IEmailJobQueueService _queue;
    private readonly ILogger<EmailJobWorkerService> _logger;
    private readonly string _host;
    private readonly int _port;
    private readonly string _username;
    private readonly string _password;
    private readonly SmtpClient _smtp = new();

    public EmailJobWorkerService(
        IEmailJobQueueService queue,
        ILogger<EmailJobWorkerService> logger,
        IOptions<AppConfiguration> appConfiguration
    )
    {
        _queue = queue;
        _logger = logger;
        var config = appConfiguration.Value;
        _host = config.Email.Host;
        _port = config.Email.Port;
        _username = config.Email.Username;
        _password = config.Email.Password;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Email Worker started");

        await foreach (var job in _queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await _smtp.ConnectAsync(_host, _port, SecureSocketOptions.StartTls, stoppingToken);
                await _smtp.AuthenticateAsync(_username, _password, stoppingToken);
                await job(_smtp, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Email job failed");
            }
            finally
            {
                if (_smtp.IsConnected)
                    await _smtp.DisconnectAsync(true, stoppingToken);
            }
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await _smtp.DisconnectAsync(true, cancellationToken);
    }
}