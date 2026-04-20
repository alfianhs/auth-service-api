using AuthService.Api.Modules.Auth.Services;

namespace AuthService.Api.Extensions;

public static class ServiceCollectionExtension
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        // Services from modules
        services.AddScoped<IAuthService, Modules.Auth.Services.AuthService>();
        
        return services;
    }
}