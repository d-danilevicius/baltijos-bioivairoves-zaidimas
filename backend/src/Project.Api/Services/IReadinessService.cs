namespace Project.Api.Services;

public interface IReadinessService
{
    Task<bool> IsReadyAsync(CancellationToken cancellationToken);
}
