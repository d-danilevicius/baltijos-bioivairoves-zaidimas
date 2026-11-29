using System.ComponentModel.DataAnnotations;

namespace Project.Api.Security;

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
