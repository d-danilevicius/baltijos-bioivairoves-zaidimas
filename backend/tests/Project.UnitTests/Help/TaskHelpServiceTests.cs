using Microsoft.Extensions.DependencyInjection;
using Project.Api.Data;
using Project.Api.Entities;
using Project.Api.Services;
using Project.UnitTests.Registration;
using Xunit;

namespace Project.UnitTests.Help;

public class TaskHelpServiceTests
{
    private const string StudentId = "student-1";

    [Fact]
    public async Task GetAsync_ForGbifTaskOfTheStudentsClass_ReturnsTheHelp()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassWithMemberAsync(db, StudentId);
        var observations = await AddObservationsAsync(db, classId, "Parus major", Season.Summer, 1);
        var taskId = await AddTaskAsync(db, classId, 1, TaskType.RecogniseSpeciesGroup, observations[0].Id);

        var result = await CreateService(db).GetAsync(StudentId, taskId, CancellationToken.None);

        Assert.Equal(StudentTaskDetailsOutcome.Found, result.Outcome);
        Assert.NotNull(result.Help);
        Assert.False(string.IsNullOrWhiteSpace(result.Help.FirstStage.Text));
    }

    [Fact]
    public async Task GetAsync_ForCommonSpecies_CountsTheObservationsOfEachOptionInTheSeasonOfTheTask()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassWithMemberAsync(db, StudentId);
        var tits = await AddObservationsAsync(db, classId, "Parus major", Season.Summer, 3);
        await AddObservationsAsync(db, classId, "Vulpes vulpes", Season.Summer, 2);
        await AddObservationsAsync(db, classId, "Parus major", Season.Winter, 5);
        var taskId = await AddTaskAsync(db, classId, 2, TaskType.CommonSpecies, tits[0].Id, ["Parus major", "Vulpes vulpes"]);

        var result = await CreateService(db).GetAsync(StudentId, taskId, CancellationToken.None);

        Assert.Equal(
            new[] { ("Parus major", "3 stebėjimai"), ("Vulpes vulpes", "2 stebėjimai") },
            result.Help!.SecondStage.Select(l => (l.Label, l.Value)));
    }

    [Fact]
    public async Task GetAsync_ForSeasonalComparison_CountsTheSpeciesInBothSeasons()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassWithMemberAsync(db, StudentId);
        var summer = await AddObservationsAsync(db, classId, "Parus major", Season.Summer, 3);
        await AddObservationsAsync(db, classId, "Parus major", Season.Winter, 1);
        await AddObservationsAsync(db, classId, "Vulpes vulpes", Season.Winter, 8);
        var taskId = await AddTaskAsync(db, classId, 3, TaskType.SeasonalComparison, summer[0].Id, ["Vasara", "Žiema"]);

        var result = await CreateService(db).GetAsync(StudentId, taskId, CancellationToken.None);

        Assert.Equal(
            new[] { ("Vasara", "3 stebėjimai"), ("Žiema", "1 stebėjimas") },
            result.Help!.SecondStage.Select(l => (l.Label, l.Value)));
    }

    [Fact]
    public async Task GetAsync_DoesNotCountObservationsOfAnotherClass()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassWithMemberAsync(db, StudentId);
        var otherClassId = await AddClassWithMemberAsync(db, "another-student", "ZZ99ZZ");
        var own = await AddObservationsAsync(db, classId, "Parus major", Season.Summer, 2);
        await AddObservationsAsync(db, otherClassId, "Parus major", Season.Summer, 6);
        var taskId = await AddTaskAsync(db, classId, 2, TaskType.CommonSpecies, own[0].Id, ["Parus major"]);

        var result = await CreateService(db).GetAsync(StudentId, taskId, CancellationToken.None);

        Assert.Equal("2 stebėjimai", Assert.Single(result.Help!.SecondStage).Value);
    }

    [Fact]
    public async Task GetAsync_ForAnObservationStoredBeforeTheHelp_ReturnsTheTextHintWithoutFailing()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassWithMemberAsync(db, StudentId);
        var observations = await AddObservationsAsync(db, classId, "Parus major", Season.Summer, 1);
        var taskId = await AddTaskAsync(db, classId, 1, TaskType.RecogniseSpeciesGroup, observations[0].Id);

        var result = await CreateService(db).GetAsync(StudentId, taskId, CancellationToken.None);

        Assert.Null(result.Help!.FirstStage.MaskedName);
        Assert.Null(result.Help.FirstStage.Photo);
        Assert.NotEmpty(result.Help.SecondStage);
    }

    [Fact]
    public async Task GetAsync_ForTaskOfLockedGroup_ReturnsLockedWithoutHelp()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassWithMemberAsync(db, StudentId);
        var observations = await AddObservationsAsync(db, classId, "Parus major", Season.Summer, 1);
        await AddTaskAsync(db, classId, 1, TaskType.ObservationQuestion, observations[0].Id);
        var lockedTaskId = await AddTaskAsync(db, classId, 2, TaskType.CommonSpecies, observations[0].Id, ["Parus major"]);

        var result = await CreateService(db).GetAsync(StudentId, lockedTaskId, CancellationToken.None);

        Assert.Equal(StudentTaskDetailsOutcome.Locked, result.Outcome);
        Assert.Null(result.Help);
    }

    [Fact]
    public async Task GetAsync_ForTaskOfAnotherClass_ReturnsNotFound()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await AddClassWithMemberAsync(db, StudentId);
        var otherClassId = await AddClassWithMemberAsync(db, "another-student", "ZZ99ZZ");
        var observations = await AddObservationsAsync(db, otherClassId, "Parus major", Season.Summer, 1);
        var otherTaskId = await AddTaskAsync(db, otherClassId, 1, TaskType.RecogniseSpeciesGroup, observations[0].Id);

        var result = await CreateService(db).GetAsync(StudentId, otherTaskId, CancellationToken.None);

        Assert.Equal(StudentTaskDetailsOutcome.NotFound, result.Outcome);
        Assert.Null(result.Help);
    }

    [Fact]
    public async Task GetAsync_ForTaskWithoutAnObservation_ReturnsNotFound()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassWithMemberAsync(db, StudentId);
        var taskId = await AddTaskAsync(db, classId, 1, TaskType.TeacherTask, null, source: TaskSource.Teacher);

        var result = await CreateService(db).GetAsync(StudentId, taskId, CancellationToken.None);

        Assert.Equal(StudentTaskDetailsOutcome.NotFound, result.Outcome);
    }

    [Fact]
    public async Task GetAsync_ForMissingTask_ReturnsNotFound()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await AddClassWithMemberAsync(db, StudentId);

        var result = await CreateService(db).GetAsync(StudentId, Guid.NewGuid(), CancellationToken.None);

        Assert.Equal(StudentTaskDetailsOutcome.NotFound, result.Outcome);
    }

    [Fact]
    public async Task GetAsync_ForStudentWithoutAClass_ReturnsNotFound()
    {
        using var factory = await TestServiceFactory.CreateAsync();
        using var scope = factory.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classId = await AddClassWithMemberAsync(db, "another-student");
        var observations = await AddObservationsAsync(db, classId, "Parus major", Season.Summer, 1);
        var taskId = await AddTaskAsync(db, classId, 1, TaskType.RecogniseSpeciesGroup, observations[0].Id);

        var result = await CreateService(db).GetAsync(StudentId, taskId, CancellationToken.None);

        Assert.Equal(StudentTaskDetailsOutcome.NotFound, result.Outcome);
    }

    private static TaskHelpService CreateService(ApplicationDbContext db) => new(db, new TaskHintBuilder());

    private static async Task<Guid> AddClassWithMemberAsync(ApplicationDbContext db, string studentId, string code = "AB12CD")
    {
        var schoolClass = new SchoolClass { Id = Guid.NewGuid(), Name = "7a", Code = code, OwnerId = "teacher-1", CreatedAtUtc = DateTime.UtcNow };
        db.Classes.Add(schoolClass);
        db.ClassMemberships.Add(new ClassMembership
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            ClassId = schoolClass.Id,
            StartedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        return schoolClass.Id;
    }

    private static async Task<List<Observation>> AddObservationsAsync(ApplicationDbContext db, Guid classId, string species, Season season, int count)
    {
        var observations = Enumerable.Range(0, count).Select(_ => new Observation
        {
            Id = Guid.NewGuid(),
            ClassId = classId,
            GbifKey = Random.Shared.NextInt64(),
            Species = species,
            GbifClass = "Aves",
            Family = "Paridae",
            Latitude = 54.7,
            Longitude = 25.3,
            Locality = "Vilnius",
            ObservedOn = new DateOnly(2026, 7, 12),
            Season = season
        }).ToList();
        db.Observations.AddRange(observations);
        await db.SaveChangesAsync();
        return observations;
    }

    private static async Task<Guid> AddTaskAsync(
        ApplicationDbContext db,
        Guid classId,
        int group,
        TaskType type,
        Guid? observationId,
        string[]? options = null,
        TaskSource source = TaskSource.Gbif)
    {
        var task = new ClassTask
        {
            Id = Guid.NewGuid(),
            ClassId = classId,
            Type = type,
            Source = source,
            DifficultyGroup = group,
            Question = "Question",
            CorrectAnswer = "Answer",
            Options = options,
            ObservationId = observationId
        };
        db.ClassTasks.Add(task);
        await db.SaveChangesAsync();
        return task.Id;
    }
}
