using Microsoft.EntityFrameworkCore;
using Project.Api.Data;
using Project.Api.Entities;

namespace Project.Api.Services;

public class TaskHelpService : ITaskHelpService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly TaskHintBuilder _hintBuilder;

    public TaskHelpService(ApplicationDbContext dbContext, TaskHintBuilder hintBuilder)
    {
        _dbContext = dbContext;
        _hintBuilder = hintBuilder;
    }

    public async Task<TaskHelpResult> GetAsync(string studentId, Guid taskId, CancellationToken cancellationToken)
    {
        // The same access rules as the task itself: own class and an unlocked group
        var (outcome, task) = await _dbContext.FindTaskForStudentAsync(studentId, taskId, cancellationToken);
        if (task is null)
        {
            return outcome == StudentTaskDetailsOutcome.Locked ? TaskHelpResult.Locked() : TaskHelpResult.NotFound();
        }

        // A teacher task has no observation, so it has no help
        var observation = task.ObservationId is null
            ? null
            : await _dbContext.Observations.AsNoTracking().FirstOrDefaultAsync(o => o.Id == task.ObservationId, cancellationToken);
        if (observation is null)
        {
            return TaskHelpResult.NotFound();
        }

        var counts = await LoadCountsAsync(task, cancellationToken);

        return TaskHelpResult.Found(_hintBuilder.Build(task, observation, counts));
    }

    // The numbers of observations by species and season, only for the tasks that compare them
    private async Task<Dictionary<(string Species, Season Season), int>> LoadCountsAsync(ClassTask task, CancellationToken cancellationToken)
    {
        if (task.Type is not (TaskType.CommonSpecies or TaskType.SeasonalComparison))
        {
            return new Dictionary<(string Species, Season Season), int>();
        }

        var groups = await _dbContext.Observations
            .AsNoTracking()
            .Where(o => o.ClassId == task.ClassId)
            .GroupBy(o => new { o.Species, o.Season })
            .Select(g => new { g.Key.Species, g.Key.Season, Count = g.Count() })
            .ToListAsync(cancellationToken);

        return groups.ToDictionary(g => (g.Species, g.Season), g => g.Count);
    }
}
