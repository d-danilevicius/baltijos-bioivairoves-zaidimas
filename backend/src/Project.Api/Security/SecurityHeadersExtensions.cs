namespace Project.Api.Security;

public static class SecurityHeadersExtensions
{
    // FR-014: safe headers for the responses of /api only; the headers of the web pages belong to the deployment
    public static IApplicationBuilder UseApiSecurityHeaders(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            if (context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.OnStarting(() =>
                {
                    var headers = context.Response.Headers;
                    headers["X-Content-Type-Options"] = "nosniff";
                    headers["Referrer-Policy"] = "no-referrer";
                    headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
                    headers["X-Frame-Options"] = "DENY";
                    return Task.CompletedTask;
                });
            }

            await next();
        });
}
