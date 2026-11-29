using System.Globalization;
using Microsoft.AspNetCore.Authentication;

namespace Project.Api.Security;

// FR-009: the start time of the session is kept in the authentication properties of the cookie
public static class SessionStartProperty
{
    public const string StartedAtUtcKey = "session-started-utc";

    public static AuthenticationProperties Create(DateTimeOffset startedAt) => new()
    {
        IsPersistent = false,
        Items = { [StartedAtUtcKey] = startedAt.ToString("O", CultureInfo.InvariantCulture) }
    };

    public static bool TryReadStart(AuthenticationProperties properties, out DateTimeOffset startedAt)
    {
        startedAt = default;
        return properties.Items.TryGetValue(StartedAtUtcKey, out var value)
            && DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out startedAt);
    }
}
