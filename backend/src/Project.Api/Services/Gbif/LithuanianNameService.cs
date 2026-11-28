using Project.Api.Entities;
using Project.Api.Integrations.Gbif;

namespace Project.Api.Services;

public class LithuanianNameService : ILithuanianNameService
{
    private readonly IGbifClient _gbifClient;
    private readonly ILogger<LithuanianNameService> _logger;

    public LithuanianNameService(IGbifClient gbifClient, ILogger<LithuanianNameService> logger)
    {
        _gbifClient = gbifClient;
        _logger = logger;
    }

    public async Task FillAsync(
        IReadOnlyList<Observation> observations,
        IReadOnlyList<ClassTask> tasks,
        CancellationToken cancellationToken)
    {
        var taskObservationIds = tasks.Select(t => t.ObservationId).OfType<Guid>().ToHashSet();
        var speciesKeys = observations
            .Where(o => taskObservationIds.Contains(o.Id))
            .Select(o => o.SpeciesKey)
            .OfType<long>()
            .Distinct();

        // One request after another; the first failure ends the step, so the tasks are still created (the name is only a help)
        foreach (var speciesKey in speciesKeys)
        {
            if (!await TrySetNameAsync(observations, speciesKey, cancellationToken))
            {
                return;
            }
        }
    }

    private async Task<bool> TrySetNameAsync(IReadOnlyList<Observation> observations, long speciesKey, CancellationToken cancellationToken)
    {
        try
        {
            var name = await _gbifClient.GetLithuanianNameAsync(speciesKey, cancellationToken);
            foreach (var observation in observations.Where(o => o.SpeciesKey == speciesKey))
            {
                observation.LithuanianName = name;
            }

            return true;
        }
        catch (Exception exception) when (exception is GbifUnavailableException or OperationCanceledException)
        {
            _logger.LogWarning(exception, "Lithuanian names were not loaded; the tasks are created without them");
            return false;
        }
    }
}
