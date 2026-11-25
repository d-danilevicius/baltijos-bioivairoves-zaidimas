using Project.Api.DTOs.Responses;

namespace Project.Api.Services;

public class TaskHelpResult
{
    public StudentTaskDetailsOutcome Outcome { get; private init; }

    public HelpResponse? Help { get; private init; }

    public static TaskHelpResult Found(HelpResponse help) => new() { Outcome = StudentTaskDetailsOutcome.Found, Help = help };

    public static TaskHelpResult NotFound() => new() { Outcome = StudentTaskDetailsOutcome.NotFound };

    public static TaskHelpResult Locked() => new() { Outcome = StudentTaskDetailsOutcome.Locked };
}
