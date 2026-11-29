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
