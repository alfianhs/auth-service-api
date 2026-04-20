using AuthService.Api.Infrastructure.Services;

namespace AuthService.Api.Infrastructure.Extensions;

public static class ServiceCollectionExtension
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
    {
        services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        services.AddScoped<IEmailSmtpService, EmailSmtpService>();
        services.AddSingleton<IEmailJobQueueService, EmailJobQueueService>();
        services.AddHostedService<EmailJobWorkerService>();
        services.AddSingleton<IEmailTemplateRendererService, EmailTemplateRendererService>();

        return services;
    }
}