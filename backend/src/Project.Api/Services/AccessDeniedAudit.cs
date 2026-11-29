using System.Security.Claims;
using Project.Api.Entities;
using Project.Api.Security;

namespace Project.Api.Services;

public class AccessDeniedAudit : IAccessDeniedAudit
{
    private readonly AccessDeniedThrottle _throttle;
    private readonly IActionLogWriter _actionLogWriter;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AccessDeniedAudit> _logger;

    public AccessDeniedAudit(
        AccessDeniedThrottle throttle,
        IActionLogWriter actionLogWriter,
        TimeProvider timeProvider,
        ILogger<AccessDeniedAudit> logger)
    {
        _throttle = throttle;
        _actionLogWriter = actionLogWriter;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    // FR-007: only the user id and the time are written; nothing from the request. A failure never changes the 403.
    public async Task WriteAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId) || !_throttle.TryAcquire(userId))
        {
            return;
        }

        try
        {
            var occurred = _timeProvider.GetUtcNow().UtcDateTime;
            await _actionLogWriter.WriteAsync(userId, ActionName.Access.Denied, occurred, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogWarning("Access.Denied entry was not written for user {UserId}: {ExceptionType}", userId, exception.GetType().Name);
        }
    }
}
