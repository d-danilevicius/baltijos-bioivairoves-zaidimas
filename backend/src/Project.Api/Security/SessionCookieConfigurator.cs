using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Project.Api.Security;

// FR-005, FR-009, FR-010: the inactivity time, the application clock and one validation of the principal:
// first the absolute time, then the standard Identity security stamp check
public class SessionCookieConfigurator : IConfigureNamedOptions<CookieAuthenticationOptions>
{
    private readonly SessionSettings _settings;
    private readonly TimeProvider _timeProvider;
    private readonly AbsoluteSessionValidator _absoluteValidator;

    public SessionCookieConfigurator(IOptions<SessionSettings> settings, TimeProvider timeProvider)
    {
        _settings = settings.Value;
        _timeProvider = timeProvider;
        _absoluteValidator = new AbsoluteSessionValidator(settings, timeProvider);
    }

    public void Configure(string? name, CookieAuthenticationOptions options)
    {
        if (name != IdentityConstants.ApplicationScheme)
        {
            return;
        }

        options.TimeProvider = _timeProvider;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(_settings.InactivityMinutes);
        options.Events.OnValidatePrincipal = ValidatePrincipalAsync;
    }

    public void Configure(CookieAuthenticationOptions options) => Configure(Options.DefaultName, options);

    private async Task ValidatePrincipalAsync(CookieValidatePrincipalContext context)
    {
        await _absoluteValidator.ValidateAsync(context);
        if (context.Principal is not null)
        {
            await SecurityStampValidator.ValidatePrincipalAsync(context);
        }
    }
}

public static class SessionSecurityStampExtensions
{
    // The security stamp is checked at the configured interval, with the application clock
    public static IServiceCollection AddSessionSecurityStamp(this IServiceCollection services)
    {
        services.AddOptions<SecurityStampValidatorOptions>().Configure<IOptions<SessionSettings>, TimeProvider>(
            (options, settings, timeProvider) =>
            {
                options.ValidationInterval = TimeSpan.FromMinutes(settings.Value.SecurityStampMinutes);
                options.TimeProvider = timeProvider;
            });

        return services;
    }
}
