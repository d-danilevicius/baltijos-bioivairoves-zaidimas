using System.Text.Json;
using Project.Api.Entities;
using Project.Api.Services;
using Project.UnitTests.Gbif;
using Xunit;

namespace Project.UnitTests.Help;

public class TaskHintBuilderTests
{
    private const string PhotoUrl = "https://photos.example.org/1.jpg";

    private static readonly IReadOnlyDictionary<(string Species, Season Season), int> NoCounts =
        new Dictionary<(string Species, Season Season), int>();

    private readonly TaskHintBuilder _builder = new();

    [Fact]
    public void Build_ForSpeciesGroupWithPhotoAndName_ShowsThePhotoAndTheNameWithHiddenLetters()
    {
        var observation = Observation(withName: true, withPhoto: true);

        var help = _builder.Build(Task(TaskType.RecogniseSpeciesGroup), observation, NoCounts);

        Assert.Equal(NameMask.Hide("Didžioji zylė"), help.FirstStage.MaskedName);
        Assert.NotNull(help.FirstStage.Photo);
        Assert.Equal(PhotoUrl, help.FirstStage.Photo.Url);
        Assert.Equal("CC BY-NC 4.0", help.FirstStage.Photo.License);
        Assert.Equal("https://example.org/photos/1", help.FirstStage.Photo.SourceUrl);
        Assert.Equal("Jane Photographer", help.FirstStage.Photo.Creator);
        Assert.Equal("Some Owner", help.FirstStage.Photo.RightsHolder);
        Assert.Equal("https://creativecommons.org/licenses/by-nc/4.0/", help.FirstStage.Photo.LicenseUrl);
        Assert.Equal("iNaturalist research-grade observations", help.FirstStage.Photo.DatasetName);
        Assert.False(string.IsNullOrWhiteSpace(help.FirstStage.Text));
    }

    [Fact]
    public void Build_ForSpeciesGroupWithOnlyAName_ShowsOnlyTheName()
    {
        var help = _builder.Build(Task(TaskType.RecogniseSpeciesGroup), Observation(withName: true), NoCounts);

        Assert.NotNull(help.FirstStage.MaskedName);
        Assert.Null(help.FirstStage.Photo);
    }

    [Fact]
    public void Build_ForSpeciesGroupWithOnlyAPhoto_ShowsOnlyThePhoto()
    {
        var help = _builder.Build(Task(TaskType.RecogniseSpeciesGroup), Observation(withPhoto: true), NoCounts);

        Assert.Null(help.FirstStage.MaskedName);
        Assert.NotNull(help.FirstStage.Photo);
    }

    [Fact]
    public void Build_ForSpeciesGroupWithoutANameAndPhoto_ShowsTheTextHint()
    {
        var help = _builder.Build(Task(TaskType.RecogniseSpeciesGroup), Observation(), NoCounts);

        Assert.Equal("Pagalvok, ar ši rūšis skraido, auga, šliaužia ar plaukioja, ir kokiai grupei tokie organizmai priklauso.", help.FirstStage.Text);
        Assert.Null(help.FirstStage.MaskedName);
        Assert.Null(help.FirstStage.Photo);
    }

    [Fact]
    public void Build_ForSpeciesGroup_SecondStageShowsTheNameTheFamilyAndThePlace()
    {
        var help = _builder.Build(Task(TaskType.RecogniseSpeciesGroup), Observation(withName: true), NoCounts);

        Assert.Equal(
            new[] { ("Lietuviškas pavadinimas", "Didžioji zylė"), ("Šeima", "Paridae"), ("Vieta", "Verkių regioninis parkas") },
            help.SecondStage.Select(l => (l.Label, l.Value)));
    }

    [Fact]
    public void Build_ForSpeciesGroupWithoutAName_SecondStageHasNoNameLine()
    {
        var help = _builder.Build(Task(TaskType.RecogniseSpeciesGroup), Observation(), NoCounts);

        Assert.DoesNotContain(help.SecondStage, l => l.Label == "Lietuviškas pavadinimas");
        Assert.Contains(help.SecondStage, l => l.Label == "Šeima");
    }

    [Fact]
    public void Build_ForSpeciesGroupWithoutAnyData_SecondStageIsNeverEmpty()
    {
        var observation = Observation();
        observation.Family = null;
        observation.Locality = null;

        var help = _builder.Build(Task(TaskType.RecogniseSpeciesGroup), observation, NoCounts);

        var line = Assert.Single(help.SecondStage);
        Assert.Equal(help.FirstStage.Text, line.Value);
    }

    [Theory]
    [InlineData(Season.Spring, "pavasarį")]
    [InlineData(Season.Summer, "vasarą")]
    [InlineData(Season.Autumn, "rudenį")]
    [InlineData(Season.Winter, "žiemą")]
    public void Build_ForObservationQuestion_FirstStageNamesOnlyTheSeason(Season season, string expected)
    {
        var observation = TestObservations.Create("Parus major", month: 7, season: season);

        var help = _builder.Build(Task(TaskType.ObservationQuestion), observation, NoCounts);

        Assert.Equal($"Stebėjimas atliktas {expected}.", help.FirstStage.Text);
    }

    [Fact]
    public void Build_ForObservationQuestion_SecondStageShowsTheDateInWords()
    {
        var observation = TestObservations.Create("Parus major", season: Season.Summer);
        observation.ObservedOn = new DateOnly(2026, 7, 24);

        var help = _builder.Build(Task(TaskType.ObservationQuestion), observation, NoCounts);

        var line = Assert.Single(help.SecondStage);
        Assert.Equal("Stebėjimo data", line.Label);
        Assert.Equal("2026 m. liepos 24 d.", line.Value);
    }

    [Fact]
    public void Build_ForObservationQuestionWithoutADate_ShowsTheSeasonInTheFirstStageAndTheTextHintInTheSecond()
    {
        var observation = TestObservations.Create("Parus major", month: null);

        var help = _builder.Build(Task(TaskType.ObservationQuestion), observation, NoCounts);

        Assert.StartsWith("Stebėjimas atliktas ", help.FirstStage.Text);
        Assert.Equal(HintTexts.MonthFallback, Assert.Single(help.SecondStage).Value);
    }

    [Fact]
    public void Build_ForCommonSpecies_FirstStageTellsToCountTheSpecies()
    {
        var help = _builder.Build(Task(TaskType.CommonSpecies, options: ["Parus major", "Vulpes vulpes"]), Observation(), NoCounts);

        Assert.Equal("Suskaičiuok, kiek kartų pasikartoja kiekviena rūšis.", help.FirstStage.Text);
    }

    [Fact]
    public void Build_ForCommonSpecies_SecondStageListsEachOptionWithItsNumberOfObservations()
    {
        var counts = new Dictionary<(string Species, Season Season), int>
        {
            [("Parus major", Season.Summer)] = 7,
            [("Vulpes vulpes", Season.Summer)] = 1
        };

        var help = _builder.Build(Task(TaskType.CommonSpecies, options: ["Parus major", "Vulpes vulpes", "Apis mellifera"]), Observation(), counts);

        Assert.Equal(
            new[] { ("Parus major", "7 stebėjimai"), ("Vulpes vulpes", "1 stebėjimas"), ("Apis mellifera", "0 stebėjimų") },
            help.SecondStage.Select(l => (l.Label, l.Value)));
    }

    [Fact]
    public void Build_ForCommonSpecies_CountsOnlyTheSeasonOfTheObservation()
    {
        var counts = new Dictionary<(string Species, Season Season), int>
        {
            [("Parus major", Season.Summer)] = 4,
            [("Parus major", Season.Winter)] = 9
        };

        var help = _builder.Build(Task(TaskType.CommonSpecies, options: ["Parus major"]), Observation(), counts);

        Assert.Equal("4 stebėjimai", Assert.Single(help.SecondStage).Value);
    }

    [Fact]
    public void Build_ForSeasonalComparison_FirstStageTellsToCompareTheSeasons()
    {
        var help = _builder.Build(Task(TaskType.SeasonalComparison, options: ["Vasara", "Žiema"]), Observation(), NoCounts);

        Assert.Equal("Palygink, kiek kartų ši rūšis pastebėta kiekvieną sezoną.", help.FirstStage.Text);
    }

    [Fact]
    public void Build_ForSeasonalComparison_SecondStageShowsTheNumbersOfBothSeasonsAsText()
    {
        var counts = new Dictionary<(string Species, Season Season), int>
        {
            [("Parus major", Season.Summer)] = 7,
            [("Parus major", Season.Winter)] = 3
        };

        var help = _builder.Build(Task(TaskType.SeasonalComparison, options: ["Vasara", "Žiema"]), Observation(), counts);

        Assert.Equal(
            new[] { ("Vasara", "7 stebėjimai"), ("Žiema", "3 stebėjimai") },
            help.SecondStage.Select(l => (l.Label, l.Value)));
    }

    [Theory]
    [InlineData(TaskType.RecogniseSpeciesGroup)]
    [InlineData(TaskType.CommonSpecies)]
    [InlineData(TaskType.ObservationQuestion)]
    [InlineData(TaskType.SeasonalComparison)]
    public void Build_ForAnObservationWithoutANameAndPhoto_NeverReturnsAnEmptyStage(TaskType type)
    {
        var help = _builder.Build(Task(type, options: ["Vasara", "Žiema"]), Observation(), NoCounts);

        Assert.False(string.IsNullOrWhiteSpace(help.FirstStage.Text));
        Assert.NotEmpty(help.SecondStage);
        Assert.All(help.SecondStage, l => Assert.False(string.IsNullOrWhiteSpace(l.Value)));
    }

    [Theory]
    [InlineData(TaskType.RecogniseSpeciesGroup)]
    [InlineData(TaskType.CommonSpecies)]
    [InlineData(TaskType.ObservationQuestion)]
    [InlineData(TaskType.SeasonalComparison)]
    public void Build_NeverContainsTheGbifClassTheCoordinatesOrAnyPhotoTitle(TaskType type)
    {
        var observation = Observation(withName: true, withPhoto: true);
        observation.GbifClass = "Aves";
        observation.Latitude = 55.123456;
        observation.Longitude = 24.654321;

        var help = _builder.Build(Task(type, correctAnswer: "Paukščiai", options: ["Vasara", "Žiema"]), observation, NoCounts);

        var json = JsonSerializer.Serialize(help);
        Assert.DoesNotContain("Aves", json);
        Assert.DoesNotContain("55.123456", json);
        Assert.DoesNotContain("24.654321", json);
        Assert.DoesNotContain("title", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("description", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Build_ForSpeciesGroup_DoesNotContainTheCorrectAnswer()
    {
        var observation = Observation(withName: true, withPhoto: true);

        var help = _builder.Build(Task(TaskType.RecogniseSpeciesGroup, correctAnswer: "Paukščiai"), observation, NoCounts);

        Assert.DoesNotContain("Paukščiai", JsonSerializer.Serialize(help));
    }

    [Theory]
    [InlineData(TaskType.ObservationQuestion)]
    [InlineData(TaskType.SeasonalComparison)]
    public void Build_ForTasksThatNameTheSpecies_FirstStageShowsThePhotoAndTheNameWithHiddenLetters(TaskType type)
    {
        var observation = Observation(withName: true, withPhoto: true);

        var help = _builder.Build(Task(type, options: ["Vasara", "Žiema"]), observation, NoCounts);

        Assert.Equal(PhotoUrl, help.FirstStage.Photo?.Url);
        Assert.NotNull(help.FirstStage.MaskedName);
        Assert.NotEqual(observation.LithuanianName, help.FirstStage.MaskedName);
    }

    [Theory]
    [InlineData(TaskType.ObservationQuestion)]
    [InlineData(TaskType.SeasonalComparison)]
    public void Build_ForTasksThatNameTheSpeciesWithoutANameAndPhoto_FirstStageHasOnlyTheText(TaskType type)
    {
        var help = _builder.Build(Task(type, options: ["Vasara", "Žiema"]), Observation(), NoCounts);

        Assert.Null(help.FirstStage.Photo);
        Assert.Null(help.FirstStage.MaskedName);
        Assert.False(string.IsNullOrWhiteSpace(help.FirstStage.Text));
    }

    [Fact]
    public void Build_ForCommonSpecies_FirstStageNeverShowsThePhotoOrTheName()
    {
        var observation = Observation(withName: true, withPhoto: true);

        var help = _builder.Build(Task(TaskType.CommonSpecies, options: ["Parus major"]), observation, NoCounts);

        Assert.Null(help.FirstStage.Photo);
        Assert.Null(help.FirstStage.MaskedName);
    }

    private static ClassTask Task(TaskType type, string correctAnswer = "Answer", string[]? options = null) => new()
    {
        Id = Guid.NewGuid(),
        ClassId = TestObservations.ClassId,
        Type = type,
        DifficultyGroup = 1,
        Question = "Question",
        CorrectAnswer = correctAnswer,
        Options = options
    };

    [Theory]
    [InlineData("CC BY 4.0")]
    [InlineData("CC BY-NC 4.0")]
    public void Build_ForAnOldRecordWithoutACreatorAndALicenceThatNeedsOne_ShowsNoPhoto(string licence)
    {
        var observation = Observation(withName: true, withPhoto: true, photoLicense: licence, photoCreator: null);

        var help = _builder.Build(Task(TaskType.RecogniseSpeciesGroup), observation, NoCounts);

        Assert.Null(help.FirstStage.Photo);
        Assert.NotNull(help.FirstStage.MaskedName);
    }

    [Fact]
    public void Build_ForAnOldRecordWithoutACreatorAndWithCc0_ShowsThePhoto()
    {
        var observation = Observation(withPhoto: true, photoLicense: "CC0 1.0", photoCreator: null, photoRightsHolder: null);

        var help = _builder.Build(Task(TaskType.RecogniseSpeciesGroup), observation, NoCounts);

        Assert.NotNull(help.FirstStage.Photo);
        Assert.Null(help.FirstStage.Photo.Creator);
        Assert.Equal("https://creativecommons.org/publicdomain/zero/1.0/", help.FirstStage.Photo.LicenseUrl);
    }

    [Fact]
    public void Build_ForARecordWithOnlyARightsHolderAndCcBy_ShowsNoPhoto()
    {
        var observation = Observation(withPhoto: true, photoLicense: "CC BY 4.0", photoCreator: null, photoRightsHolder: "Some Owner");

        var help = _builder.Build(Task(TaskType.RecogniseSpeciesGroup), observation, NoCounts);

        Assert.Null(help.FirstStage.Photo);
    }

    private static Observation Observation(
        bool withName = false,
        bool withPhoto = false,
        string photoLicense = "CC BY-NC 4.0",
        string? photoCreator = "Jane Photographer",
        string? photoRightsHolder = "Some Owner")
    {
        var observation = TestObservations.Create("Parus major", "Aves", 7, Season.Summer);
        observation.Family = "Paridae";
        observation.Locality = "Verkių regioninis parkas";
        observation.DatasetName = "iNaturalist research-grade observations";
        if (withName)
        {
            observation.LithuanianName = "Didžioji zylė";
        }

        if (withPhoto)
        {
            observation.PhotoUrl = PhotoUrl;
            observation.PhotoLicense = photoLicense;
            observation.PhotoSourceUrl = "https://example.org/photos/1";
            observation.PhotoCreator = photoCreator;
            observation.PhotoRightsHolder = photoRightsHolder;
        }

        return observation;
    }
}
