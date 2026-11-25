using Project.Api.Entities;

namespace Project.Api.Services;

public interface ILithuanianNameService
{
    // Sets the Lithuanian name on the observations of the species named in the tasks; a failure leaves the names empty
    Task FillAsync(IReadOnlyList<Observation> observations, IReadOnlyList<ClassTask> tasks, CancellationToken cancellationToken);
}
