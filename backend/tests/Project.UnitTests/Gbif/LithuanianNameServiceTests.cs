using Microsoft.Extensions.Logging.Abstractions;
using Project.Api.Entities;
using Project.Api.Services;
using Xunit;

namespace Project.UnitTests.Gbif;

public class LithuanianNameServiceTests
{
    private const long TitKey = 100;
    private const long FoxKey = 200;

    [Fact]
    public async Task FillAsync_WithANameOfASpeciesInATask_SetsItOnAllObservationsOfTheSpecies()
    {
        var client = new FakeGbifClient();
        client.Names[TitKey] = "Didžioji zylė";
        var chosen = Observation("Parus major", TitKey);
        var opposite = Observation("Parus major", TitKey, Season.Winter);
        var service = CreateService(client);

        await service.FillAsync(new[] { chosen, opposite }, TasksFor(chosen), CancellationToken.None);

        Assert.Equal("Didžioji zylė", chosen.LithuanianName);
        Assert.Equal("Didžioji zylė", opposite.LithuanianName);
    }

    [Fact]
    public async Task FillAsync_WhenGbifHasNoLithuanianName_LeavesTheNameEmpty()
    {
        var observation = Observation("Parus major", TitKey);
        var service = CreateService(new FakeGbifClient());

        await service.FillAsync(new[] { observation }, TasksFor(observation), CancellationToken.None);

        Assert.Null(observation.LithuanianName);
    }

    [Fact]
    public async Task FillAsync_AsksOnlyForTheSpeciesNamedInTheTasks()
    {
        var client = new FakeGbifClient();
        var inTask = Observation("Parus major", TitKey);
        var notInTask = Observation("Vulpes vulpes", FoxKey);
        var service = CreateService(client);

        await service.FillAsync(new[] { inTask, notInTask }, TasksFor(inTask), CancellationToken.None);

        Assert.Equal(new[] { TitKey }, client.NameCalls);
    }

    [Fact]
    public async Task FillAsync_WithSeveralTasksOfTheSameSpecies_AsksOnceForTheSpecies()
    {
        var client = new FakeGbifClient();
        var first = Observation("Parus major", TitKey);
        var second = Observation("Parus major", TitKey);
        var service = CreateService(client);

        await service.FillAsync(new[] { first, second }, TasksFor(first, second), CancellationToken.None);

        Assert.Single(client.NameCalls);
    }

    [Fact]
    public async Task FillAsync_WhenTheObservationHasNoSpeciesKey_DoesNotAskGbif()
    {
        var client = new FakeGbifClient();
        var observation = Observation("Parus major", null);
        var service = CreateService(client);

        await service.FillAsync(new[] { observation }, TasksFor(observation), CancellationToken.None);

        Assert.Empty(client.NameCalls);
        Assert.Null(observation.LithuanianName);
    }

    [Fact]
    public async Task FillAsync_WhenATaskHasNoObservation_DoesNotAskGbif()
    {
        var client = new FakeGbifClient();
        var observation = Observation("Parus major", TitKey);
        var task = new ClassTask { Id = Guid.NewGuid(), ClassId = TestObservations.ClassId, Question = "Q", CorrectAnswer = "A", ObservationId = null };
        var service = CreateService(client);

        await service.FillAsync(new[] { observation }, new[] { task }, CancellationToken.None);

        Assert.Empty(client.NameCalls);
    }

    [Fact]
    public async Task FillAsync_WhenGbifIsNotAvailable_DoesNotThrowAndStopsAsking()
    {
        var client = new FakeGbifClient { NamesFail = true };
        var first = Observation("Parus major", TitKey);
        var second = Observation("Vulpes vulpes", FoxKey);
        var service = CreateService(client);

        await service.FillAsync(new[] { first, second }, TasksFor(first, second), CancellationToken.None);

        Assert.Single(client.NameCalls);
        Assert.Null(first.LithuanianName);
        Assert.Null(second.LithuanianName);
    }

    [Fact]
    public async Task FillAsync_WhenTheTimeLimitHasEnded_DoesNotThrowAndLeavesTheNamesEmpty()
    {
        var client = new FakeGbifClient();
        client.Names[TitKey] = "Didžioji zylė";
        var observation = Observation("Parus major", TitKey);
        using var timeLimit = new CancellationTokenSource();
        await timeLimit.CancelAsync();
        var service = CreateService(client);

        await service.FillAsync(new[] { observation }, TasksFor(observation), timeLimit.Token);

        Assert.Null(observation.LithuanianName);
    }

    private static LithuanianNameService CreateService(FakeGbifClient client) =>
        new(client, NullLogger<LithuanianNameService>.Instance);

    private static Observation Observation(string species, long? speciesKey, Season season = Season.Summer)
    {
        var observation = TestObservations.Create(species, season: season);
        observation.SpeciesKey = speciesKey;
        return observation;
    }

    private static List<ClassTask> TasksFor(params Observation[] observations) =>
        observations.Select(o => new ClassTask
        {
            Id = Guid.NewGuid(),
            ClassId = TestObservations.ClassId,
            Question = "Question",
            CorrectAnswer = "Answer",
            ObservationId = o.Id
        }).ToList();
}
