using Microsoft.EntityFrameworkCore;
using Project.Api.Data;

namespace Project.Api.Services;

public class ReadinessService : IReadinessService
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);

    private readonly ApplicationDbContext _dbContext;
    private readonly ILogger<ReadinessService> _logger;

    public ReadinessService(ApplicationDbContext dbContext, ILogger<ReadinessService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    // FR-013: only true or false; the reason goes to the server log without the connection string
    public async Task<bool> IsReadyAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);

        try
        {
            if (await _dbContext.Database.CanConnectAsync(timeout.Token))
            {
                return true;
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // the database did not answer within the time limit
        }

        _logger.LogWarning("Readiness check failed: the database is not reachable");
        return false;
    }
}
