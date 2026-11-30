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
            TaskType.RecogniseSpeciesGroup => WithSpeciesData(HintTexts.SpeciesGroup, observation),
            TaskType.ObservationQuestion => WithSpeciesData(MonthText(observation), observation),
            // The observation of this task is of the most common species, so its photo and name would be the answer
            TaskType.CommonSpecies => TextOnly(HintTexts.CommonSpecies),
            _ => WithSpeciesData(HintTexts.SeasonalComparison, observation)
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

    // The species of these tasks is named in the question, so its photo and its name with hidden letters are not the answer
    private static HelpFirstStageResponse WithSpeciesData(string text, Observation observation) => new()
    {
        Text = text,
        MaskedName = observation.LithuanianName is null ? null : NameMask.Hide(observation.LithuanianName),
        Photo = ToPhoto(observation)
    };

    private static HelpPhotoResponse? ToPhoto(Observation observation) =>
        observation.PhotoUrl is null
        || observation.PhotoLicense is null
        || !PhotoPolicy.HasRequiredCredit(observation.PhotoLicense, observation.PhotoCreator)
            ? null
            : new HelpPhotoResponse
            {
                Url = observation.PhotoUrl,
                DatasetName = observation.DatasetName,
                License = observation.PhotoLicense,
                SourceUrl = observation.PhotoSourceUrl,
                Creator = observation.PhotoCreator,
                RightsHolder = observation.PhotoRightsHolder,
                LicenseUrl = PhotoPolicy.LicenceUrl(observation.PhotoLicense)
            };

    private static string MonthText(Observation observation) =>
        $"Stebėjimas atliktas {SeasonName.Accusative(observation.Season)}.";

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
