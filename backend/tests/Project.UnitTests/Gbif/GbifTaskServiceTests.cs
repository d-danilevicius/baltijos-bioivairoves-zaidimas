using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Project.Api.Data;
using Project.Api.Entities;
using Project.Api.Integrations.Gbif;
using Project.Api.Services;
using Project.UnitTests.Registration;
using Xunit;

namespace Project.UnitTests.Gbif;

public class GbifTaskServiceTests
{
    private const string OwnerId = "teacher-1";
    private const double Latitude = 55.0;
    private const double Longitude = 24.0;
    private const string PhotoHost = "photos.example.org";
    private const long TitSpeciesKey = 5231190;

    [Fact]
    public async Task CreateAsync_WithEnoughObservations_SavesLocationSeasonObservationsAndTasks()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassAsync(db);
        var service = CreateService(db, CreateClientWithEnoughObservations());

        var result = await service.CreateAsync(OwnerId, classId, Latitude, Longitude, Season.Summer, CancellationToken.None);

        Assert.Equal(GbifTaskOutcome.Created, result.Outcome);
        var stored = await db.Classes.AsNoTracking().SingleAsync(c => c.Id == classId);
        Assert.Equal(Latitude, stored.Latitude);
        Assert.Equal(Longitude, stored.Longitude);
        Assert.Equal(Season.Summer, stored.Season);
        Assert.Equal(result.CreatedCount, await db.ClassTasks.CountAsync());
        Assert.Equal(22, await db.Observations.CountAsync());
        Assert.Equal(12, await db.Observations.CountAsync(o => o.Season == Season.Summer));
        Assert.Equal(10, await db.Observations.CountAsync(o => o.Season == Season.Winter));
    }

    [Fact]
    public async Task CreateAsync_WithEnoughObservations_CreatesTasksOfAllFourTypes()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassAsync(db);
        var service = CreateService(db, CreateClientWithEnoughObservations());

        await service.CreateAsync(OwnerId, classId, Latitude, Longitude, Season.Summer, CancellationToken.None);

        var types = await db.ClassTasks.Select(t => t.Type).Distinct().ToListAsync();
        Assert.Equal(4, types.Count);
        Assert.InRange(await db.ClassTasks.CountAsync(), 4, 9);
    }

    [Fact]
    public async Task CreateAsync_WithFewerThanTenObservations_SavesNothing()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassAsync(db);
        var client = new FakeGbifClient().With(Season.Summer, Occurrences("Parus major", "Aves", 9, 6));
        var service = CreateService(db, client);

        var result = await service.CreateAsync(OwnerId, classId, Latitude, Longitude, Season.Summer, CancellationToken.None);

        Assert.Equal(GbifTaskOutcome.TooFewObservations, result.Outcome);
        await AssertNothingSavedAsync(db, classId);
    }

    [Fact]
    public async Task CreateAsync_WhenObservationsAreFartherThanTenKilometres_DoesNotCountThem()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassAsync(db);
        var far = Occurrences("Parus major", "Aves", 12, 6, latitude: Latitude + 0.5);
        var service = CreateService(db, new FakeGbifClient().With(Season.Summer, far));

        var result = await service.CreateAsync(OwnerId, classId, Latitude, Longitude, Season.Summer, CancellationToken.None);

        Assert.Equal(GbifTaskOutcome.TooFewObservations, result.Outcome);
    }

    [Fact]
    public async Task CreateAsync_WhenGbifFails_SavesNothing()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassAsync(db);
        var client = CreateClientWithEnoughObservations();
        client.Fails = true;
        var service = CreateService(db, client);

        var result = await service.CreateAsync(OwnerId, classId, Latitude, Longitude, Season.Summer, CancellationToken.None);

        Assert.Equal(GbifTaskOutcome.GbifUnavailable, result.Outcome);
        await AssertNothingSavedAsync(db, classId);
    }

    [Fact]
    public async Task CreateAsync_WhenTwoGbifRequestsTogetherTakeLongerThanTheLimit_ReturnsGbifUnavailableAndSavesNothing()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassAsync(db);
        var client = CreateClientWithEnoughObservations();
        client.Delay = TimeSpan.FromMilliseconds(700);
        var service = CreateService(db, client, timeoutSeconds: 1);

        var result = await service.CreateAsync(OwnerId, classId, Latitude, Longitude, Season.Summer, CancellationToken.None);

        Assert.Equal(GbifTaskOutcome.GbifUnavailable, result.Outcome);
        await AssertNothingSavedAsync(db, classId);
    }

    [Fact]
    public async Task CreateAsync_WhenCallerCancels_ThrowsOperationCanceledNotGbifUnavailable()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassAsync(db);
        var client = CreateClientWithEnoughObservations();
        client.Delay = TimeSpan.FromSeconds(5);
        var service = CreateService(db, client);
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.CreateAsync(OwnerId, classId, Latitude, Longitude, Season.Summer, cancellation.Token));
    }

    [Fact]
    public async Task CreateAsync_WhenClassAlreadyHasGbifTasks_ReturnsAlreadyCreatedAndDoesNotCallGbif()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassAsync(db);
        var firstClient = CreateClientWithEnoughObservations();
        await CreateService(db, firstClient).CreateAsync(OwnerId, classId, Latitude, Longitude, Season.Summer, CancellationToken.None);
        var tasksBefore = await db.ClassTasks.CountAsync();
        var secondClient = CreateClientWithEnoughObservations();

        var result = await CreateService(db, secondClient).CreateAsync(OwnerId, classId, Latitude, Longitude, Season.Winter, CancellationToken.None);

        Assert.Equal(GbifTaskOutcome.AlreadyCreated, result.Outcome);
        Assert.Equal(0, secondClient.Calls);
        Assert.Equal(tasksBefore, await db.ClassTasks.CountAsync());
    }

    [Fact]
    public async Task CreateAsync_WhenAnotherRequestFinishesFirst_ReturnsAlreadyCreated()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassAsync(db);
        var slowClient = CreateClientWithEnoughObservations();
        var fired = false;
        slowClient.OnSearch = async () =>
        {
            if (fired) return;
            fired = true;
            using var otherScope = factory.ServiceProvider.CreateScope();
            var otherDb = otherScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await CreateService(otherDb, CreateClientWithEnoughObservations())
                .CreateAsync(OwnerId, classId, Latitude, Longitude, Season.Summer, CancellationToken.None);
        };

        var result = await CreateService(db, slowClient).CreateAsync(OwnerId, classId, Latitude, Longitude, Season.Summer, CancellationToken.None);

        // The in-memory database has no transactions; that nothing is left half-saved is checked with PostgreSQL in the integration tests
        Assert.Equal(GbifTaskOutcome.AlreadyCreated, result.Outcome);
    }

    [Fact]
    public async Task CreateAsync_WhenClassBelongsToAnotherTeacher_ReturnsForbiddenWithoutCallingGbif()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassAsync(db);
        var client = CreateClientWithEnoughObservations();

        var result = await CreateService(db, client).CreateAsync("teacher-2", classId, Latitude, Longitude, Season.Summer, CancellationToken.None);

        Assert.Equal(GbifTaskOutcome.Forbidden, result.Outcome);
        Assert.Equal(0, client.Calls);
        await AssertNothingSavedAsync(db, classId);
    }

    [Fact]
    public async Task CreateAsync_WhenClassDoesNotExist_ReturnsNotFound()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var result = await CreateService(db, new FakeGbifClient()).CreateAsync(OwnerId, Guid.NewGuid(), Latitude, Longitude, Season.Summer, CancellationToken.None);

        Assert.Equal(GbifTaskOutcome.NotFound, result.Outcome);
    }

    [Fact]
    public async Task CreateAsync_WhenOppositeSeasonHasFewObservations_CreatesTasksWithoutSeasonalComparison()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassAsync(db);
        var client = new FakeGbifClient().With(Season.Summer, SummerOccurrences());
        var service = CreateService(db, client);

        var result = await service.CreateAsync(OwnerId, classId, Latitude, Longitude, Season.Summer, CancellationToken.None);

        Assert.Equal(GbifTaskOutcome.Created, result.Outcome);
        Assert.False(await db.ClassTasks.AnyAsync(t => t.Type == TaskType.SeasonalComparison));
        Assert.True(await db.ClassTasks.AnyAsync());
    }

    [Fact]
    public async Task CreateAsync_WithObservationOfProtectedSpecies_StoresItsIucnCategory()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassAsync(db);
        var occurrences = SummerOccurrences().Append(
            new GbifOccurrence(9999, "Ciconia nigra", "Aves", "Ciconiidae", Latitude, Longitude, "Miskas", new DateOnly(2025, 6, 1), "Dataset", "CC0_1_0", "VU"));
        var service = CreateService(db, new FakeGbifClient().With(Season.Summer, occurrences));

        await service.CreateAsync(OwnerId, classId, Latitude, Longitude, Season.Summer, CancellationToken.None);

        var stored = await db.Observations.SingleAsync(o => o.GbifKey == 9999);
        Assert.Equal("VU", stored.IucnCategory);
    }

    [Fact]
    public async Task CreateAsync_WithALithuanianNameOfASpeciesInATask_SavesItOnTheObservationsOfTheSpecies()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassAsync(db);
        var client = CreateClientWithNames();
        client.Names[TitSpeciesKey] = "Didžioji zylė";

        await CreateService(db, client).CreateAsync(OwnerId, classId, Latitude, Longitude, Season.Summer, CancellationToken.None);

        var tits = await db.Observations.AsNoTracking().Where(o => o.Species == "Parus major").ToListAsync();
        Assert.NotEmpty(tits);
        Assert.All(tits, o => Assert.Equal("Didžioji zylė", o.LithuanianName));
        Assert.DoesNotContain(await db.Observations.AsNoTracking().Where(o => o.Species != "Parus major").ToListAsync(), o => o.LithuanianName is not null);
    }

    [Fact]
    public async Task CreateAsync_WhenTheNameRequestsFail_StillCreatesTheTasksWithoutNames()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassAsync(db);
        var client = CreateClientWithNames();
        client.NamesFail = true;

        var result = await CreateService(db, client).CreateAsync(OwnerId, classId, Latitude, Longitude, Season.Summer, CancellationToken.None);

        Assert.Equal(GbifTaskOutcome.Created, result.Outcome);
        Assert.True(await db.ClassTasks.AnyAsync());
        Assert.DoesNotContain(await db.Observations.AsNoTracking().ToListAsync(), o => o.LithuanianName is not null);
    }

    [Fact]
    public async Task CreateAsync_WhenTheNamesDoNotFitInTheTimeLimit_StillCreatesTheTasksWithoutNames()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassAsync(db);
        var client = CreateClientWithNames();
        client.Names[TitSpeciesKey] = "Didžioji zylė";
        client.Delay = TimeSpan.FromMilliseconds(300);
        client.NameDelay = TimeSpan.FromSeconds(10);
        var started = DateTime.UtcNow;

        var result = await CreateService(db, client, timeoutSeconds: 1).CreateAsync(OwnerId, classId, Latitude, Longitude, Season.Summer, CancellationToken.None);

        Assert.Equal(GbifTaskOutcome.Created, result.Outcome);
        Assert.True(DateTime.UtcNow - started < TimeSpan.FromSeconds(5), "The names must use only the time that is left of the one limit.");
        Assert.DoesNotContain(await db.Observations.AsNoTracking().ToListAsync(), o => o.LithuanianName is not null);
    }

    [Fact]
    public async Task CreateAsync_AsksForTheNameOfEachSpeciesOnlyOnce()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassAsync(db);
        var client = CreateClientWithNames();

        await CreateService(db, client).CreateAsync(OwnerId, classId, Latitude, Longitude, Season.Summer, CancellationToken.None);

        Assert.NotEmpty(client.NameCalls);
        Assert.InRange(client.NameCalls.Count, 1, 9);
        Assert.Equal(client.NameCalls.Count, client.NameCalls.Distinct().Count());
    }

    [Fact]
    public async Task CreateAsync_WithAnAllowedPhoto_SavesThePhotoOnTheObservation()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassAsync(db);
        var photo = new GbifPhoto($"https://{PhotoHost}/photos/1.jpg", "http://creativecommons.org/licenses/by-nc/4.0/", "https://example.org/photos/1", "Jane Photographer");
        var occurrences = SummerOccurrences().Append(
            new GbifOccurrence(8888, "Parus major", "Aves", "Paridae", Latitude, Longitude, "Place", new DateOnly(2025, 6, 2), "Dataset", "CC0_1_0", null, TitSpeciesKey, [photo]));
        var client = new FakeGbifClient().With(Season.Summer, occurrences).With(Season.Winter, WinterOccurrences());

        await CreateService(db, client).CreateAsync(OwnerId, classId, Latitude, Longitude, Season.Summer, CancellationToken.None);

        var stored = await db.Observations.AsNoTracking().SingleAsync(o => o.GbifKey == 8888);
        Assert.Equal($"https://{PhotoHost}/photos/1.jpg", stored.PhotoUrl);
        Assert.Equal("CC BY-NC 4.0", stored.PhotoLicense);
        Assert.Equal("https://example.org/photos/1", stored.PhotoSourceUrl);
        Assert.Equal(TitSpeciesKey, stored.SpeciesKey);
    }

    [Fact]
    public async Task CreateAsync_WhenTheFirstPhotoIsNotAllowed_SavesTheFirstAllowedPhoto()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassAsync(db);
        var rejected = new GbifPhoto("http://" + PhotoHost + "/photos/http.jpg", "http://creativecommons.org/licenses/by-nc/4.0/", "https://example.org/photos/0");
        var otherHost = new GbifPhoto("https://other.example.org/photos/2.jpg", "http://creativecommons.org/licenses/by-nc/4.0/", "https://example.org/photos/2");
        var allowed = new GbifPhoto($"https://{PhotoHost}/photos/3.jpg", "http://creativecommons.org/licenses/by/4.0/", "https://example.org/photos/3", "Jane Photographer");
        var occurrences = SummerOccurrences().Append(
            new GbifOccurrence(8888, "Parus major", "Aves", "Paridae", Latitude, Longitude, "Place", new DateOnly(2025, 6, 2), "Dataset", "CC0_1_0", null, TitSpeciesKey, [rejected, otherHost, allowed]));
        var client = new FakeGbifClient().With(Season.Summer, occurrences).With(Season.Winter, WinterOccurrences());

        await CreateService(db, client).CreateAsync(OwnerId, classId, Latitude, Longitude, Season.Summer, CancellationToken.None);

        var stored = await db.Observations.AsNoTracking().SingleAsync(o => o.GbifKey == 8888);
        Assert.Equal($"https://{PhotoHost}/photos/3.jpg", stored.PhotoUrl);
        Assert.Equal("CC BY 4.0", stored.PhotoLicense);
    }

    [Fact]
    public async Task CreateAsync_WithAPhotoFromANotAllowedHost_SavesTheObservationWithoutThePhoto()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassAsync(db);
        var photo = new GbifPhoto("https://other.example.org/photos/1.jpg", "http://creativecommons.org/licenses/by-nc/4.0/", null);
        var occurrences = SummerOccurrences().Append(
            new GbifOccurrence(8888, "Parus major", "Aves", "Paridae", Latitude, Longitude, "Place", new DateOnly(2025, 6, 2), "Dataset", "CC0_1_0", null, TitSpeciesKey, [photo]));
        var client = new FakeGbifClient().With(Season.Summer, occurrences).With(Season.Winter, WinterOccurrences());

        await CreateService(db, client).CreateAsync(OwnerId, classId, Latitude, Longitude, Season.Summer, CancellationToken.None);

        var stored = await db.Observations.AsNoTracking().SingleAsync(o => o.GbifKey == 8888);
        Assert.Null(stored.PhotoUrl);
        Assert.Null(stored.PhotoLicense);
        Assert.Null(stored.PhotoSourceUrl);
    }

    [Fact]
    public async Task CreateAsync_WhenGbifFails_DoesNotAskForNames()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassAsync(db);
        var client = CreateClientWithNames();
        client.Fails = true;

        var result = await CreateService(db, client).CreateAsync(OwnerId, classId, Latitude, Longitude, Season.Summer, CancellationToken.None);

        Assert.Equal(GbifTaskOutcome.GbifUnavailable, result.Outcome);
        Assert.Empty(client.NameCalls);
    }

    private static GbifTaskService CreateService(ApplicationDbContext db, IGbifClient client, int timeoutSeconds = 10)
    {
        var options = Options.Create(new GbifOptions
        {
            BaseUrl = "https://api.gbif.org/v1/",
            TimeoutSeconds = timeoutSeconds,
            PhotoHosts = [PhotoHost]
        });

        return new GbifTaskService(
            db,
            client,
            options,
            new GbifTaskFactory(new Random(1)),
            new SeasonalTaskFactory(new Random(1)),
            new LithuanianNameService(client, NullLogger<LithuanianNameService>.Instance),
            new PhotoPolicy(options),
            NullLogger<GbifTaskService>.Instance);
    }

    private static async Task<Guid> AddClassAsync(ApplicationDbContext db)
    {
        var schoolClass = new SchoolClass { Id = Guid.NewGuid(), Name = "7a", Code = "AB12CD", OwnerId = OwnerId, CreatedAtUtc = DateTime.UtcNow };
        db.Classes.Add(schoolClass);
        await db.SaveChangesAsync();
        return schoolClass.Id;
    }

    private static async Task AssertNothingSavedAsync(ApplicationDbContext db, Guid classId)
    {
        db.ChangeTracker.Clear();
        var stored = await db.Classes.AsNoTracking().SingleAsync(c => c.Id == classId);
        Assert.Null(stored.Season);
        Assert.Null(stored.Latitude);
        Assert.Equal(0, await db.Observations.CountAsync());
        Assert.Equal(0, await db.ClassTasks.CountAsync());
    }

    // The same observations as CreateClientWithEnoughObservations, with GBIF species keys; Parus major is always named in a task
    private static FakeGbifClient CreateClientWithNames() =>
        new FakeGbifClient()
            .With(Season.Summer, WithSpeciesKeys(SummerOccurrences()))
            .With(Season.Winter, WithSpeciesKeys(WinterOccurrences()));

    private static List<GbifOccurrence> WithSpeciesKeys(List<GbifOccurrence> occurrences) =>
        occurrences
            .Select(o => o with { SpeciesKey = SpeciesKeys[o.Species!] })
            .ToList();

    private static readonly Dictionary<string, long> SpeciesKeys = new()
    {
        ["Parus major"] = TitSpeciesKey,
        ["Vulpes vulpes"] = 5219243,
        ["Apis mellifera"] = 1341976,
        ["Rana temporaria"] = 2426750
    };

    private static FakeGbifClient CreateClientWithEnoughObservations() =>
        new FakeGbifClient()
            .With(Season.Summer, SummerOccurrences())
            .With(Season.Winter, WinterOccurrences());

    // 12 summer observations: Parus major 5, Vulpes vulpes 4, Apis mellifera 3
    private static List<GbifOccurrence> SummerOccurrences() =>
        Occurrences("Parus major", "Aves", 4, 6, 100)
            .Concat(Occurrences("Vulpes vulpes", "Mammalia", 3, 7, 200))
            .Concat(Occurrences("Apis mellifera", "Insecta", 3, 8, 300))
            .Concat(Occurrences("Rana temporaria", "Amphibia", 2, 6, 350)).ToList();

    // 10 winter observations: Parus major 3, Vulpes vulpes 6, Apis mellifera 1
    private static List<GbifOccurrence> WinterOccurrences() =>
        Occurrences("Parus major", "Aves", 3, 12, 400)
            .Concat(Occurrences("Vulpes vulpes", "Mammalia", 6, 1, 500))
            .Concat(Occurrences("Apis mellifera", "Insecta", 1, 2, 600)).ToList();

    private static List<GbifOccurrence> Occurrences(
        string species,
        string gbifClass,
        int count,
        int month,
        long firstKey = 1,
        double latitude = Latitude,
        long? speciesKey = null,
        GbifPhoto? photo = null) =>
        Enumerable.Range(0, count)
            .Select(i => new GbifOccurrence(firstKey + i, species, gbifClass, "Family", latitude, Longitude, "Place", new DateOnly(2025, month, 10), "Dataset", "CC0_1_0", null, speciesKey, photo is null ? null : [photo]))
            .ToList();
}
