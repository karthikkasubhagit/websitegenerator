using AiWebsiteBuilder.Api.Services;

namespace AiWebsiteBuilder.Api.Middleware;

public sealed class AdminAccessMiddleware(RequestDelegate next)
{
    private static readonly HashSet<string> MutatingMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        HttpMethods.Post,
        HttpMethods.Put,
        HttpMethods.Delete
    };

    public async Task InvokeAsync(HttpContext context, IAdminAccessValidator validator)
    {
        if (context.Request.Path.StartsWithSegments("/api")
            && MutatingMethods.Contains(context.Request.Method)
            && !validator.IsValid(context.Request))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "Admin access is required." });
            return;
        }

        await next(context);
    }
}
