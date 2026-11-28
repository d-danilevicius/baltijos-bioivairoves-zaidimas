namespace Project.Api.Services;

public interface ITaskHelpService
{
    Task<TaskHelpResult> GetAsync(string studentId, Guid taskId, CancellationToken cancellationToken);
}
