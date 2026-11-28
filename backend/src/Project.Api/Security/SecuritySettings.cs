using System.ComponentModel.DataAnnotations;

namespace Project.Api.Security;

// FR-018 / VT-002: values and allowed ranges of the security settings
public class LockoutSettings
{
    public const string SectionName = "Lockout";

    [Range(1, 100)]
    public int MaxFailedAttempts { get; set; } = 5;

    [Range(1, 1440)]
    public int Minutes { get; set; } = 15;
}

public class RateLimitSettings
{
    public const string SectionName = "RateLimits";

    [Range(1, 10000)]
    public int LoginPerMinute { get; set; } = 120;

    [Range(1, 10000)]
    public int JoinClassPerMinute { get; set; } = 60;

    [Range(1, 10000)]
    public int RegisterPerMinute { get; set; } = 60;
}

public class SessionSettings
{
    public const string SectionName = "Session";

    [Range(1, 24)]
    public int AbsoluteHours { get; set; } = 2;

    [Range(1, 1440)]
    public int InactivityMinutes { get; set; } = 15;

    [Range(1, 60)]
    public int SecurityStampMinutes { get; set; } = 5;
}

public class ForwardedProxySettings
{
    public const string SectionName = "ForwardedHeaders";

    public string[] KnownProxies { get; set; } = [];

    // address with a prefix length, for example 172.18.0.0/16
    public string[] KnownNetworks { get; set; } = [];
}

public class DataProtectionSettings
{
    public const string SectionName = "DataProtection";

    public string KeysPath { get; set; } = string.Empty;
}
