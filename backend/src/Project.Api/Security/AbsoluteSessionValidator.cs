using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Options;

namespace Project.Api.Security;

// FR-009: a session ends after the configured hours since the login, even when the user is active
public class AbsoluteSessionValidator
{
    private readonly TimeSpan _limit;
    private readonly TimeProvider _timeProvider;

    public AbsoluteSessionValidator(IOptions<SessionSettings> settings, TimeProvider timeProvider)
    {
        _limit = TimeSpan.FromHours(settings.Value.AbsoluteHours);
        _timeProvider = timeProvider;
    }

    public Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        if (IsWithinLimit(context.Properties))
        {
            return Task.CompletedTask;
        }

        context.RejectPrincipal();
        return context.HttpContext.SignOutAsync(context.Scheme.Name);
    }

    private bool IsWithinLimit(AuthenticationProperties properties)
    {
        if (!SessionStartProperty.TryReadStart(properties, out var startedAt))
        {
            return false;
        }

        var age = _timeProvider.GetUtcNow() - startedAt;
        return age >= TimeSpan.Zero && age < _limit;
    }
}
