using System;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Project.Api.Authorization;
using Project.Api.Security;

namespace Project.Api.Services;

public static class AuthenticationCookieExtensions
{
    public static IServiceCollection AddAuthenticationCookieConfiguration(this IServiceCollection services)
    {
        // Ensure a TimeProvider is available and replaceable in tests
        services.TryAddSingleton<System.TimeProvider>(System.TimeProvider.System);

        // Configure cookie parameters for the Identity application scheme
        services.Configure<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme, options =>
        {
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.SlidingExpiration = true;

            // Default events to avoid redirects for API endpoints
            options.Events = new CookieAuthenticationEvents
            {
                OnRedirectToLogin = ctx =>
                {
                    if (IsApiRequest(ctx.Request))
                    {
                        return UnauthenticatedResponse.WriteAsync(ctx.Response);
                    }

                    ctx.Response.Redirect(ctx.RedirectUri);
                    return System.Threading.Tasks.Task.CompletedTask;
                },
                OnRedirectToAccessDenied = async ctx =>
                {
                    if (IsApiRequest(ctx.Request))
                    {
                        // FR-007: every 403 of the policies and of Forbid() passes here
                        var audit = ctx.HttpContext.RequestServices.GetRequiredService<IAccessDeniedAudit>();
                        await audit.WriteAsync(ctx.HttpContext.User, ctx.HttpContext.RequestAborted);
                        await AccessDeniedResponse.WriteAsync(ctx.Response);
                        return;
                    }

                    ctx.Response.Redirect(ctx.RedirectUri);
                }
            };
        });

        // Inactivity time, clock and the validation of the principal (absolute time, then security stamp)
        services.AddSingleton<IConfigureOptions<CookieAuthenticationOptions>, SessionCookieConfigurator>();
        services.AddSessionSecurityStamp();

        return services;
    }

    private static bool IsApiRequest(HttpRequest req)
    {
        return req.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase);
    }
}
