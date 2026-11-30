using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Project.Api.Data;
using Project.Api.Entities;
using Project.Api.Services;
using Project.IntegrationTests.Classes;
using Project.IntegrationTests.Gbif;

namespace Project.IntegrationTests.Help;

public class HelpEndpointTests : IClassFixture<GbifApiFixture>
{
    private const string Species = "Parus major";
    private const string LithuanianName = "Didžioji zylė";
    private const string Latitude = "55.123456";
    private const string Longitude = "24.654321";

    private static long _nextGbifKey = 9_000_000;

    private readonly GbifApiFixture _fixture;

    public HelpEndpointTests(GbifApiFixture fixture)
    {
        _fixture = fixture;
        _fixture.Gbif.Reset();
    }

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();

    private static IEnumerable<(string Label, string Value)> SecondStage(JsonElement help) =>
        help.GetProperty("secondStage").EnumerateArray()
            .Select(l => (l.GetProperty("label").GetString()!, l.GetProperty("value").GetString()!));

    private async Task<(ClassTestClient Teacher, ClassTestClient Student, string ClassId)> CreateClassWithStudentAsync()
    {
        var teacher = await ClassTestClient.LoginAsync(_fixture, RoleName.Teacher);
        var created = await ReadJsonAsync(await teacher.CreateAsync("7a"));
        var student = await ClassTestClient.LoginAsync(_fixture, RoleName.Student);
        (await student.JoinAsync(created.GetProperty("code").GetString()!)).EnsureSuccessStatusCode();
        return (teacher, student, created.GetProperty("id").GetString()!);
    }

    // The GBIF client is replaced by a fake in the tests, so the observations and the task are stored directly:
    // 3 summer and 2 winter observations of the great tit and 1 summer observation of the fox
    private async Task<string> AddGbifTaskAsync(string classId, TaskType type, int group = 1, bool withHelpData = true, string? iucnCategory = null, string photoLicense = "CC BY-NC 4.0", string? photoCreator = "Jane Photographer")
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var id = Guid.Parse(classId);
        var main = CreateObservation(id, Species, Season.Summer, withHelpData, iucnCategory, photoLicense, photoCreator);
        db.Observations.AddRange(
            main,
            CreateObservation(id, Species, Season.Summer),
            CreateObservation(id, Species, Season.Summer),
            CreateObservation(id, Species, Season.Winter),
            CreateObservation(id, Species, Season.Winter),
            CreateObservation(id, "Vulpes vulpes", Season.Summer));
        var task = new ClassTask
        {
            Id = Guid.NewGuid(),
            ClassId = id,
            Type = type,
            Source = TaskSource.Gbif,
            DifficultyGroup = group,
            Question = "Question",
            CorrectAnswer = type switch
            {
                TaskType.RecogniseSpeciesGroup => "Paukščiai",
                TaskType.CommonSpecies => Species,
                TaskType.SeasonalComparison => "Vasara",
                _ => "7"
            },
            Options = type switch
            {
                TaskType.RecogniseSpeciesGroup => ["Paukščiai", "Žinduoliai", "Vabzdžiai", "Ropliai"],
                TaskType.CommonSpecies => [Species, "Vulpes vulpes"],
                TaskType.SeasonalComparison => ["Vasara", "Žiema"],
                _ => null
            },
            ObservationId = main.Id
        };
        db.ClassTasks.Add(task);
        await db.SaveChangesAsync();
        return task.Id.ToString();
    }

    private static Observation CreateObservation(Guid classId, string species, Season season, bool withHelpData = false, string? iucnCategory = null, string photoLicense = "CC BY-NC 4.0", string? photoCreator = "Jane Photographer") => new()
    {
        Id = Guid.NewGuid(),
        ClassId = classId,
        GbifKey = Interlocked.Increment(ref _nextGbifKey),
        Species = species,
        GbifClass = "Aves",
        Family = "Paridae",
        Latitude = double.Parse(Latitude, System.Globalization.CultureInfo.InvariantCulture),
        Longitude = double.Parse(Longitude, System.Globalization.CultureInfo.InvariantCulture),
        Locality = "Verkių regioninis parkas",
        ObservedOn = new DateOnly(2026, 7, 24),
        DatasetName = "iNaturalist research-grade observations",
        License = "CC_BY_4_0",
        IucnCategory = iucnCategory,
        Season = season,
        LithuanianName = withHelpData ? LithuanianName : null,
        PhotoUrl = withHelpData ? "https://photos.example.org/photos/1.jpg" : null,
        PhotoLicense = withHelpData ? photoLicense : null,
        PhotoSourceUrl = withHelpData ? "https://example.org/photos/1" : null,
        PhotoCreator = withHelpData ? photoCreator : null,
        PhotoRightsHolder = withHelpData ? "Some Owner" : null
    };

    private async Task<string> AddTeacherTaskAsync(string classId, int group)
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var task = new ClassTask
        {
            Id = Guid.NewGuid(),
            ClassId = Guid.Parse(classId),
            Type = TaskType.TeacherTask,
            Source = TaskSource.Teacher,
            DifficultyGroup = group,
            Title = "Mokyklos kiemas",
            Question = "Kokį paukštį matote ant stogo?",
            CorrectAnswer = "Žvirblis"
        };
        db.ClassTasks.Add(task);
        await db.SaveChangesAsync();
        return task.Id.ToString();
    }

    [Theory]
    [InlineData(TaskType.RecogniseSpeciesGroup)]
    [InlineData(TaskType.CommonSpecies)]
    [InlineData(TaskType.ObservationQuestion)]
    [InlineData(TaskType.SeasonalComparison)]
    public async Task GetHelp_ForEachGbifTaskType_Returns200WithBothStages(TaskType type)
    {
        var (_, student, classId) = await CreateClassWithStudentAsync();
        var taskId = await AddGbifTaskAsync(classId, type);

        var response = await student.GetTaskHelpAsync(taskId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var help = await ReadJsonAsync(response);
        Assert.False(string.IsNullOrWhiteSpace(help.GetProperty("firstStage").GetProperty("text").GetString()));
        Assert.NotEmpty(help.GetProperty("secondStage").EnumerateArray());
    }

    [Fact]
    public async Task GetHelp_ForSpeciesGroup_ReturnsTheMaskedNameThePhotoAndTheDetails()
    {
        var (_, student, classId) = await CreateClassWithStudentAsync();
        var taskId = await AddGbifTaskAsync(classId, TaskType.RecogniseSpeciesGroup);

        var help = await ReadJsonAsync(await student.GetTaskHelpAsync(taskId));

        var first = help.GetProperty("firstStage");
        Assert.Equal(NameMask.Hide(LithuanianName), first.GetProperty("maskedName").GetString());
        var photo = first.GetProperty("photo");
        Assert.Equal("https://photos.example.org/photos/1.jpg", photo.GetProperty("url").GetString());
        Assert.Equal("CC BY-NC 4.0", photo.GetProperty("license").GetString());
        Assert.Equal("iNaturalist research-grade observations", photo.GetProperty("datasetName").GetString());
        Assert.Equal("https://example.org/photos/1", photo.GetProperty("sourceUrl").GetString());
        Assert.Equal("Jane Photographer", photo.GetProperty("creator").GetString());
        Assert.Equal("Some Owner", photo.GetProperty("rightsHolder").GetString());
        Assert.Equal("https://creativecommons.org/licenses/by-nc/4.0/", photo.GetProperty("licenseUrl").GetString());
        Assert.Equal(
            new[] { ("Lietuviškas pavadinimas", LithuanianName), ("Šeima", "Paridae"), ("Vieta", "Verkių regioninis parkas") },
            SecondStage(help));
    }

    [Theory]
    [InlineData("CC BY 4.0")]
    [InlineData("CC BY-NC 4.0")]
    public async Task GetHelp_WhenTheStoredPhotoHasNoCreatorAndTheLicenceNeedsOne_ReturnsNoPhoto(string licence)
    {
        var (_, student, classId) = await CreateClassWithStudentAsync();
        var taskId = await AddGbifTaskAsync(classId, TaskType.RecogniseSpeciesGroup, photoLicense: licence, photoCreator: null);

        var help = await ReadJsonAsync(await student.GetTaskHelpAsync(taskId));

        var first = help.GetProperty("firstStage");
        Assert.False(first.TryGetProperty("photo", out var photo) && photo.ValueKind != JsonValueKind.Null);
        Assert.NotNull(first.GetProperty("maskedName").GetString());
    }

    [Fact]
    public async Task GetHelp_WhenTheStoredCc0PhotoHasNoCreator_ReturnsThePhoto()
    {
        var (_, student, classId) = await CreateClassWithStudentAsync();
        var taskId = await AddGbifTaskAsync(classId, TaskType.RecogniseSpeciesGroup, photoLicense: "CC0 1.0", photoCreator: null);

        var help = await ReadJsonAsync(await student.GetTaskHelpAsync(taskId));

        var photo = help.GetProperty("firstStage").GetProperty("photo");
        Assert.Equal("https://photos.example.org/photos/1.jpg", photo.GetProperty("url").GetString());
        Assert.Equal("https://creativecommons.org/publicdomain/zero/1.0/", photo.GetProperty("licenseUrl").GetString());
    }

    [Fact]
    public async Task GetHelp_ForCommonSpecies_SecondStageCountsTheObservationsOfTheSeason()
    {
        var (_, student, classId) = await CreateClassWithStudentAsync();
        var taskId = await AddGbifTaskAsync(classId, TaskType.CommonSpecies, group: 2);

        var help = await ReadJsonAsync(await student.GetTaskHelpAsync(taskId));

        // The two winter observations of the great tit are not counted
        Assert.Equal(new[] { (Species, "3 stebėjimai"), ("Vulpes vulpes", "1 stebėjimas") }, SecondStage(help));
    }

    [Fact]
    public async Task GetHelp_ForSeasonalComparison_SecondStageShowsTheNumbersOfBothSeasons()
    {
        var (_, student, classId) = await CreateClassWithStudentAsync();
        var taskId = await AddGbifTaskAsync(classId, TaskType.SeasonalComparison, group: 3);

        var help = await ReadJsonAsync(await student.GetTaskHelpAsync(taskId));

        Assert.Equal(new[] { ("Vasara", "3 stebėjimai"), ("Žiema", "2 stebėjimai") }, SecondStage(help));
    }

    [Fact]
    public async Task GetHelp_ForObservationQuestion_ReturnsTheSeasonAndTheDate()
    {
        var (_, student, classId) = await CreateClassWithStudentAsync();
        var taskId = await AddGbifTaskAsync(classId, TaskType.ObservationQuestion);

        var help = await ReadJsonAsync(await student.GetTaskHelpAsync(taskId));

        Assert.Equal("Stebėjimas atliktas vasarą.", help.GetProperty("firstStage").GetProperty("text").GetString());
        Assert.Equal(new[] { ("Stebėjimo data", "2026 m. liepos 24 d.") }, SecondStage(help));
    }

    [Fact]
    public async Task GetHelp_DoesNotReturnTheCorrectAnswerTheGbifClassOrTheCoordinates()
    {
        var (_, student, classId) = await CreateClassWithStudentAsync();
        var taskId = await AddGbifTaskAsync(classId, TaskType.RecogniseSpeciesGroup);

        var text = await (await student.GetTaskHelpAsync(taskId)).Content.ReadAsStringAsync();

        Assert.DoesNotContain("Paukščiai", text);
        Assert.DoesNotContain("Aves", text);
        Assert.DoesNotContain(Latitude, text);
        Assert.DoesNotContain(Longitude, text);
        Assert.DoesNotContain("correctAnswer", text, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("VU")]
    [InlineData("EN")]
    [InlineData("CR")]
    public async Task GetHelp_ForProtectedSpecies_DoesNotReturnTheCoordinates(string iucnCategory)
    {
        var (_, student, classId) = await CreateClassWithStudentAsync();
        var taskId = await AddGbifTaskAsync(classId, TaskType.RecogniseSpeciesGroup, iucnCategory: iucnCategory);

        var response = await student.GetTaskHelpAsync(taskId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var text = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(Latitude, text);
        Assert.DoesNotContain(Longitude, text);
    }

    [Fact]
    public async Task GetHelp_ForATaskCreatedBeforeTheHelp_ReturnsTheTextHint()
    {
        var (_, student, classId) = await CreateClassWithStudentAsync();
        var taskId = await AddGbifTaskAsync(classId, TaskType.RecogniseSpeciesGroup, withHelpData: false);

        var response = await student.GetTaskHelpAsync(taskId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var first = (await ReadJsonAsync(response)).GetProperty("firstStage");
        Assert.False(string.IsNullOrWhiteSpace(first.GetProperty("text").GetString()));
        Assert.False(first.TryGetProperty("maskedName", out var name) && name.ValueKind != JsonValueKind.Null);
        Assert.False(first.TryGetProperty("photo", out var photo) && photo.ValueKind != JsonValueKind.Null);
    }

    [Fact]
    public async Task GetHelp_DoesNotCallGbif()
    {
        var (_, student, classId) = await CreateClassWithStudentAsync();
        var taskId = await AddGbifTaskAsync(classId, TaskType.RecogniseSpeciesGroup);

        (await student.GetTaskHelpAsync(taskId)).EnsureSuccessStatusCode();

        Assert.Equal(0, _fixture.Gbif.SearchCalls);
        Assert.Equal(0, _fixture.Gbif.NameCalls);
    }

    [Fact]
    public async Task GetHelp_ForTaskOfLockedGroup_Returns403()
    {
        var (_, student, classId) = await CreateClassWithStudentAsync();
        await AddGbifTaskAsync(classId, TaskType.ObservationQuestion);
        var lockedTaskId = await AddGbifTaskAsync(classId, TaskType.CommonSpecies, group: 2);

        var response = await student.GetTaskHelpAsync(lockedTaskId);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetHelp_ForTaskOfAnotherClass_Returns404()
    {
        var (_, student, _) = await CreateClassWithStudentAsync();
        var (_, _, otherClassId) = await CreateClassWithStudentAsync();
        var otherTaskId = await AddGbifTaskAsync(otherClassId, TaskType.RecogniseSpeciesGroup);

        var response = await student.GetTaskHelpAsync(otherTaskId);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetHelp_ForTeachersTaskWithoutAnObservation_Returns404()
    {
        var (_, student, classId) = await CreateClassWithStudentAsync();
        var taskId = await AddTeacherTaskAsync(classId, 1);

        var response = await student.GetTaskHelpAsync(taskId);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetHelp_ForMissingTask_Returns404()
    {
        var (_, student, _) = await CreateClassWithStudentAsync();

        var response = await student.GetTaskHelpAsync(Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData(RoleName.Teacher)]
    [InlineData(RoleName.Administrator)]
    public async Task GetHelp_ForTeacherOrAdministrator_Returns403(string role)
    {
        var client = await ClassTestClient.LoginAsync(_fixture, role);

        var response = await client.GetTaskHelpAsync(Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetHelp_ForVisitor_Returns401()
    {
        var visitor = ClassTestClient.CreateAnonymous(_fixture);

        var response = await visitor.GetTaskHelpAsync(Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
