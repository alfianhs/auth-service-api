using RazorLight;

namespace AuthService.Api.Infrastructure.Services;

public interface IEmailTemplateRendererService
{
    Task<string> RenderTemplateAsync<T>(T model, string templateFilePath);
}

public class EmailTemplateRendererService : IEmailTemplateRendererService
{
    private readonly RazorLightEngine _engine;

    public EmailTemplateRendererService()
    {
        _engine = new RazorLightEngineBuilder()
            .UseFileSystemProject(AppContext.BaseDirectory)
            .UseMemoryCachingProvider()
            .SetOperatingAssembly(typeof(EmailTemplateRendererService).Assembly)
            .Build();
    }

    public async Task<string> RenderTemplateAsync<T>(T model, string templateFilePath)
    {
        string templatePath = $"{templateFilePath}.cshtml";
        
        try
        {
            return await _engine.CompileRenderAsync(templatePath, model);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to render email template '{templatePath}'",
                ex
            );
        }
    }
}