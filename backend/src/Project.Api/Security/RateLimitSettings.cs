using System.ComponentModel.DataAnnotations;

namespace Project.Api.Security;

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
