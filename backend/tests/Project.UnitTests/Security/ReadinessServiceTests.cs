using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Project.Api.Data;
using Project.Api.Services;
using Project.UnitTests.Registration;
using Xunit;

namespace Project.UnitTests.Security;

public class ReadinessServiceTests
{
    private readonly List<string> _logs = new();

    private ReadinessService CreateService(DbContextOptions<ApplicationDbContext> options)
    {
        var loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(new InMemoryLoggerProvider(_logs)));
        return new ReadinessService(new ApplicationDbContext(options), loggerFactory.CreateLogger<ReadinessService>());
    }

    [Fact]
    public async Task IsReadyAsync_WhenTheDatabaseAnswers_ReturnsTrue()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var ready = await CreateService(options).IsReadyAsync(CancellationToken.None);

        Assert.True(ready);
    }

    [Fact]
    public async Task IsReadyAsync_WhenTheDatabaseDoesNotAnswer_ReturnsFalse()
    {
        var ready = await CreateService(UnreachableDatabase()).IsReadyAsync(CancellationToken.None);

        Assert.False(ready);
    }

    [Fact]
    public async Task IsReadyAsync_WhenTheDatabaseDoesNotAnswer_LogsTheFailureWithoutTheConnectionString()
    {
        await CreateService(UnreachableDatabase()).IsReadyAsync(CancellationToken.None);

        Assert.NotEmpty(_logs);
        Assert.DoesNotContain(_logs, line => line.Contains("Password") || line.Contains("Port=1"));
    }

    private static DbContextOptions<ApplicationDbContext> UnreachableDatabase() =>
        new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=127.0.0.1;Port=1;Database=none;Username=none;Password=secret-value;Timeout=1")
            .Options;
}
