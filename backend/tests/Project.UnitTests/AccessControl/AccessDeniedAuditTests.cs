using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Project.Api.Entities;
using Project.Api.Security;
using Project.Api.Services;
using Xunit;

namespace Project.UnitTests.AccessControl;

public class AccessDeniedAuditTests
{
    private readonly TestTimeProvider _time = new();
    private readonly RecordingWriter _writer = new();

    private AccessDeniedAudit CreateAudit(IActionLogWriter? writer = null) =>
        new(new AccessDeniedThrottle(_time), writer ?? _writer, _time, NullLogger<AccessDeniedAudit>.Instance);

    private static ClaimsPrincipal UserWithId(string? id)
    {
        var claims = id is null ? [] : new[] { new Claim(ClaimTypes.NameIdentifier, id) };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
    }

    [Fact]
    public void TryAcquire_ForTheFirstTime_ReturnsTrue()
    {
        var throttle = new AccessDeniedThrottle(_time);

        Assert.True(throttle.TryAcquire("user-1"));
    }

    [Fact]
    public void TryAcquire_WithinOneMinute_ReturnsFalse()
    {
        var throttle = new AccessDeniedThrottle(_time);
        throttle.TryAcquire("user-1");
        _time.Advance(TimeSpan.FromSeconds(59));

        Assert.False(throttle.TryAcquire("user-1"));
    }

    [Fact]
    public void TryAcquire_AfterOneMinute_ReturnsTrueAgain()
    {
        var throttle = new AccessDeniedThrottle(_time);
        throttle.TryAcquire("user-1");
        _time.Advance(TimeSpan.FromMinutes(1));

        Assert.True(throttle.TryAcquire("user-1"));
    }

    [Fact]
    public void TryAcquire_ForAnotherUser_IsIndependent()
    {
        var throttle = new AccessDeniedThrottle(_time);
        throttle.TryAcquire("user-1");

        Assert.True(throttle.TryAcquire("user-2"));
    }

    [Fact]
    public async Task TryAcquire_With50ParallelCallsForOneUser_AllowsExactlyOne()
    {
        var throttle = new AccessDeniedThrottle(_time);

        var results = await Task.WhenAll(
            Enumerable.Range(0, 50).Select(_ => Task.Run(() => throttle.TryAcquire("user-1"))));

        Assert.Equal(1, results.Count(allowed => allowed));
    }

    [Fact]
    public async Task WriteAsync_ForTheFirstDenial_WritesOneAccessDeniedEntryForTheUser()
    {
        var audit = CreateAudit();

        await audit.WriteAsync(UserWithId("user-1"), CancellationToken.None);

        var entry = Assert.Single(_writer.Entries);
        Assert.Equal("user-1", entry.UserId);
        Assert.Equal(ActionName.Access.Denied, entry.Action);
        Assert.Equal(_time.GetUtcNow().UtcDateTime, entry.OccurredAtUtc);
    }

    [Fact]
    public async Task WriteAsync_ForASecondDenialWithinOneMinute_WritesNothing()
    {
        var audit = CreateAudit();
        await audit.WriteAsync(UserWithId("user-1"), CancellationToken.None);
        _time.Advance(TimeSpan.FromSeconds(30));

        await audit.WriteAsync(UserWithId("user-1"), CancellationToken.None);

        Assert.Single(_writer.Entries);
    }

    [Fact]
    public async Task WriteAsync_AfterOneMinute_WritesAgain()
    {
        var audit = CreateAudit();
        await audit.WriteAsync(UserWithId("user-1"), CancellationToken.None);
        _time.Advance(TimeSpan.FromMinutes(1));

        await audit.WriteAsync(UserWithId("user-1"), CancellationToken.None);

        Assert.Equal(2, _writer.Entries.Count);
    }

    [Fact]
    public async Task WriteAsync_With50ParallelCallsForOneUser_WritesOneEntry()
    {
        var audit = CreateAudit();

        await Task.WhenAll(Enumerable.Range(0, 50)
            .Select(_ => Task.Run(() => audit.WriteAsync(UserWithId("user-1"), CancellationToken.None))));

        Assert.Single(_writer.Entries);
    }

    [Fact]
    public async Task WriteAsync_ForAnotherUser_WritesItsOwnEntry()
    {
        var audit = CreateAudit();
        await audit.WriteAsync(UserWithId("user-1"), CancellationToken.None);

        await audit.WriteAsync(UserWithId("user-2"), CancellationToken.None);

        Assert.Equal(["user-1", "user-2"], _writer.Entries.Select(entry => entry.UserId));
    }

    [Fact]
    public async Task WriteAsync_WithoutUserId_WritesNothing()
    {
        var audit = CreateAudit();

        await audit.WriteAsync(UserWithId(null), CancellationToken.None);

        Assert.Empty(_writer.Entries);
    }

    [Fact]
    public async Task WriteAsync_WhenTheWriterFails_DoesNotThrow()
    {
        var audit = CreateAudit(new FailingWriter());

        var exception = await Record.ExceptionAsync(
            () => audit.WriteAsync(UserWithId("user-1"), CancellationToken.None));

        Assert.Null(exception);
    }

    [Fact]
    public async Task WriteAsync_WhenCancelled_DoesNotSwallowTheCancellation()
    {
        var audit = CreateAudit(new CancelledWriter());

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => audit.WriteAsync(UserWithId("user-1"), CancellationToken.None));
    }

    private sealed record Entry(string? UserId, string Action, DateTime OccurredAtUtc);

    private sealed class RecordingWriter : IActionLogWriter
    {
        private readonly object _lock = new();

        public List<Entry> Entries { get; } = new();

        public Task WriteAsync(string? userId, string action, DateTime occurredAtUtc, CancellationToken cancellationToken)
        {
            lock (_lock)
            {
                Entries.Add(new Entry(userId, action, occurredAtUtc));
            }

            return Task.CompletedTask;
        }
    }

    private sealed class FailingWriter : IActionLogWriter
    {
        public Task WriteAsync(string? userId, string action, DateTime occurredAtUtc, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Write failed");
    }

    private sealed class CancelledWriter : IActionLogWriter
    {
        public Task WriteAsync(string? userId, string action, DateTime occurredAtUtc, CancellationToken cancellationToken) =>
            throw new OperationCanceledException();
    }
}
