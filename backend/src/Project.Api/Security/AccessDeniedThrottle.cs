namespace Project.Api.Security;

// FR-007: at most one Access.Denied entry per user per minute; atomic for parallel requests
public class AccessDeniedThrottle
{
    private const int CleanupThreshold = 1000;
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    private readonly TimeProvider _timeProvider;
    private readonly Dictionary<string, DateTimeOffset> _lastEntries = new();
    private readonly object _lock = new();

    public AccessDeniedThrottle(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    public bool TryAcquire(string userId)
    {
        var now = _timeProvider.GetUtcNow();
        lock (_lock)
        {
            if (_lastEntries.TryGetValue(userId, out var last) && now - last < Interval)
            {
                return false;
            }

            _lastEntries[userId] = now;
            RemoveExpired(now);
            return true;
        }
    }

    private void RemoveExpired(DateTimeOffset now)
    {
        if (_lastEntries.Count < CleanupThreshold)
        {
            return;
        }

        foreach (var expired in _lastEntries.Where(entry => now - entry.Value >= Interval).Select(entry => entry.Key).ToList())
        {
            _lastEntries.Remove(expired);
        }
    }
}
