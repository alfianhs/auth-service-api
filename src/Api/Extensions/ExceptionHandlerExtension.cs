using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Features;
using AuthService.Api.Common.Responses;

namespace AuthService.Api.Extensions;

public static class ExceptionHandlerExtension
{
    public static IApplicationBuilder ApiExceptionHandler(this IApplicationBuilder app)
    {
        var configuration = app.ApplicationServices.GetRequiredService<IConfiguration>();
        var environment = configuration["Environment"];

        app.UseExceptionHandler(error =>
        {
            error.Run(async context =>
            {
                var exceptionHandlerFeature = context.Features.Get<IExceptionHandlerFeature>();
                var exception = exceptionHandlerFeature?.Error ?? new Exception();

                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                context.Response.ContentType = "application/json";

                var feature = context.Features.Get<IExceptionHandlerFeature>();
                var request = context.Features.Get<IHttpRequestFeature>();

                if (environment != null && environment == "Production")
                {
                    var response = ApiResponse<object>.Error("Something went wrong", context.Response.StatusCode);
                    await context.Response.WriteAsJsonAsync(response);
                }
                else
                {
                    if (feature != null)
                    {
                        await context.Response.WriteAsJsonAsync(new
                        {
                            status = context.Response.StatusCode,
                            message = feature.Error.Message,
                            validation = new Dictionary<string, string[]>(),
                            data = (object?)null,
                            path = request?.Path,
                            stackTrace = feature.Error.StackTrace,
                        });
                    }
                }

            });
        });

        return app;
    }
}