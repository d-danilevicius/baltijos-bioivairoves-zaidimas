using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Project.Api.Authorization;
using Project.Api.DTOs.Responses;
using Project.Api.Services;

namespace Project.Api.Controllers;

[ApiController]
[Route("api/my/tasks")]
[Authorize(Policy = PolicyName.Student)]
public class StudentTaskController : ControllerBase
{
    private readonly IStudentTaskService _studentTaskService;
    private readonly IStudentTaskDetailsService _studentTaskDetailsService;
    private readonly ITaskHelpService _taskHelpService;

    public StudentTaskController(
        IStudentTaskService studentTaskService,
        IStudentTaskDetailsService studentTaskDetailsService,
        ITaskHelpService taskHelpService)
    {
        _studentTaskService = studentTaskService;
        _studentTaskDetailsService = studentTaskDetailsService;
        _taskHelpService = taskHelpService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(StudentTaskListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetMyTasks()
    {
        var result = await _studentTaskService.GetAsync(User.GetRequiredUserId(), HttpContext.RequestAborted);

        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(StudentTaskDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyTask(Guid id)
    {
        var result = await _studentTaskDetailsService.GetAsync(User.GetRequiredUserId(), id, HttpContext.RequestAborted);

        return result.Outcome switch
        {
            StudentTaskDetailsOutcome.Found => Ok(result.Task),
            StudentTaskDetailsOutcome.Locked => Forbid(),
            _ => NotFound()
        };
    }

    // FR-060: the two-stage help of a GBIF task; a teacher's task has none
    [HttpGet("{id:guid}/help")]
    [ProducesResponseType(typeof(HelpResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyTaskHelp(Guid id)
    {
        var result = await _taskHelpService.GetAsync(User.GetRequiredUserId(), id, HttpContext.RequestAborted);

        return result.Outcome switch
        {
            StudentTaskDetailsOutcome.Found => Ok(result.Help),
            StudentTaskDetailsOutcome.Locked => Forbid(),
            _ => NotFound()
        };
    }
}
