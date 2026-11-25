using Project.Api.DTOs.Responses;
using Project.Api.Entities;

namespace Project.Api.Services;

// Builds the two stages of the help from the stored observation (FR-060, FR-061); the answer is never used
public class TaskHintBuilder
{
    public HelpResponse Build(
        ClassTask task,
        Observation observation,
        IReadOnlyDictionary<(string Species, Season Season), int> counts)
    {
        var first = task.Type switch
        {
            TaskType.RecogniseSpeciesGroup => SpeciesGroupFirstStage(observation),
            TaskType.ObservationQuestion => TextOnly(MonthText(observation)),
            TaskType.CommonSpecies => TextOnly(HintTexts.CommonSpecies),
            _ => TextOnly(HintTexts.SeasonalComparison)
        };

        var second = task.Type switch
        {
            TaskType.RecogniseSpeciesGroup => SpeciesGroupLines(observation),
            TaskType.ObservationQuestion => DateLines(observation),
            TaskType.CommonSpecies => CommonSpeciesLines(task, observation, counts),
            _ => SeasonalLines(observation, counts)
        };

        // The second stage is never empty: without data it repeats the text of the first stage
        return new HelpResponse
        {
            FirstStage = first,
            SecondStage = second.Count > 0 ? second : [Line(HintTexts.HintLabel, first.Text)]
        };
    }

    private static HelpFirstStageResponse TextOnly(string text) => new() { Text = text };

    private static HelpFirstStageResponse SpeciesGroupFirstStage(Observation observation) => new()
    {
        Text = HintTexts.SpeciesGroup,
        MaskedName = observation.LithuanianName is null ? null : NameMask.Hide(observation.LithuanianName),
        Photo = ToPhoto(observation)
    };

    private static HelpPhotoResponse? ToPhoto(Observation observation) =>
        observation.PhotoUrl is null || observation.PhotoLicense is null
            ? null
            : new HelpPhotoResponse
            {
                Url = observation.PhotoUrl,
                DatasetName = observation.DatasetName,
                License = observation.PhotoLicense,
                SourceUrl = observation.PhotoSourceUrl
            };

    private static string MonthText(Observation observation)
    {
        var position = observation.ObservedOn is null
            ? -1
            : observation.Season.Months().ToList().IndexOf(observation.ObservedOn.Value.Month);

        return position < 0
            ? HintTexts.MonthFallback
            : $"Stebėjimas atliktas {SeasonName.Genitive(observation.Season)} {HintTexts.MonthPosition(position)}.";
    }

    private static List<HelpLineResponse> SpeciesGroupLines(Observation observation) =>
        new[]
        {
            (HintTexts.NameLabel, observation.LithuanianName),
            (HintTexts.FamilyLabel, observation.Family),
            (HintTexts.PlaceLabel, observation.Locality)
        }
        .Where(line => !string.IsNullOrWhiteSpace(line.Item2))
        .Select(line => Line(line.Item1, line.Item2!))
        .ToList();

    private static List<HelpLineResponse> DateLines(Observation observation) =>
        observation.ObservedOn is null
            ? [Line(HintTexts.HintLabel, HintTexts.MonthFallback)]
            : [Line(HintTexts.DateLabel, LithuanianText.Date(observation.ObservedOn.Value))];

    private static List<HelpLineResponse> CommonSpeciesLines(
        ClassTask task,
        Observation observation,
        IReadOnlyDictionary<(string Species, Season Season), int> counts) =>
        (task.Options ?? [])
            .Select(species => Line(species, LithuanianText.Observations(Count(counts, species, observation.Season))))
            .ToList();

    // The season of the task first, then the opposite one
    private static List<HelpLineResponse> SeasonalLines(
        Observation observation,
        IReadOnlyDictionary<(string Species, Season Season), int> counts) =>
        new[] { observation.Season, observation.Season.Opposite() }
            .Select(season => Line(SeasonName.For(season), LithuanianText.Observations(Count(counts, observation.Species, season))))
            .ToList();

    private static int Count(IReadOnlyDictionary<(string Species, Season Season), int> counts, string species, Season season) =>
        counts.TryGetValue((species, season), out var count) ? count : 0;

    private static HelpLineResponse Line(string label, string value) => new() { Label = label, Value = value };
}
