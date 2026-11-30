using Project.Api.Entities;
using Project.Api.Integrations.Gbif;

namespace Project.IntegrationTests.Gbif;

// Replaces the real GBIF client in the integration tests; the tests never call the real GBIF
public sealed class FakeGbifClient : IGbifClient
{
    private const double Latitude = 55.0;
    private const double Longitude = 24.0;

    private static readonly Dictionary<string, long> SpeciesKeys = new()
    {
        ["Parus major"] = 5231190,
        ["Vulpes vulpes"] = 5219243,
        ["Apis mellifera"] = 1341976,
        ["Rana temporaria"] = 2426750
    };

    private readonly Dictionary<Season, IReadOnlyList<GbifOccurrence>> _bySeason = new();

    public bool Fails { get; set; }

    // Lithuanian names by GBIF species key; a key that is not listed has no Lithuanian name
    public Dictionary<long, string> Names { get; } = new();

    public bool NamesFail { get; set; }

    // How many GBIF requests were made; the help must not make any
    public int SearchCalls { get; private set; }

    public int NameCalls { get; private set; }

    // Makes the answer slow, so two requests at the same time overlap
    public TimeSpan Delay { get; set; }

    public void Reset()
    {
        _bySeason.Clear();
        Names.Clear();
        Fails = false;
        NamesFail = false;
        SearchCalls = 0;
        NameCalls = 0;
        Delay = TimeSpan.Zero;
    }

    // 12 summer and 10 winter observations at the point (22 stored observations)
    public void UseEnoughObservations()
    {
        _bySeason[Season.Summer] = Create("Parus major", "Aves", 4, 6, 100)
            .Concat(Create("Vulpes vulpes", "Mammalia", 3, 7, 200))
            .Concat(Create("Apis mellifera", "Insecta", 3, 8, 300))
            .Concat(Create("Rana temporaria", "Amphibia", 2, 6, 350)).ToList();
        _bySeason[Season.Winter] = Create("Parus major", "Aves", 3, 12, 400)
            .Concat(Create("Vulpes vulpes", "Mammalia", 6, 1, 500))
            .Concat(Create("Apis mellifera", "Insecta", 1, 2, 600)).ToList();
    }

    // Gives the stored observations GBIF species keys and a photo from the given host, and the great tit a Lithuanian name
    public void AddHelpData(
        string photoHost,
        string licence = "http://creativecommons.org/licenses/by-nc/4.0/",
        string? creator = "Jane Photographer",
        string? rightsHolder = "Some Owner")
    {
        foreach (var season in _bySeason.Keys.ToList())
        {
            _bySeason[season] = _bySeason[season]
                .Select(o => o with
                {
                    SpeciesKey = SpeciesKeys[o.Species!],
                    Photos = [new GbifPhoto($"https://{photoHost}/photos/{o.Key}.jpg", licence, $"https://example.org/photos/{o.Key}", creator, rightsHolder)]
                })
                .ToList();
        }

        Names[SpeciesKeys["Parus major"]] = "Didžioji zylė";
    }

    public void UseObservations(Season season, int count) =>
        _bySeason[season] = Create("Parus major", "Aves", count, 6, 700);

    public async Task<IReadOnlyList<GbifOccurrence>> SearchAsync(
        double latitude,
        double longitude,
        double radiusKm,
        Season season,
        CancellationToken cancellationToken)
    {
        SearchCalls++;
        if (Delay > TimeSpan.Zero)
        {
            await Task.Delay(Delay, cancellationToken);
        }

        if (Fails)
        {
            throw new GbifUnavailableException("GBIF is not available.");
        }

        return _bySeason.TryGetValue(season, out var occurrences) ? occurrences : Array.Empty<GbifOccurrence>();
    }

    public Task<string?> GetLithuanianNameAsync(long speciesKey, CancellationToken cancellationToken)
    {
        NameCalls++;
        if (NamesFail)
        {
            throw new GbifUnavailableException("GBIF is not available.");
        }

        return Task.FromResult(Names.GetValueOrDefault(speciesKey));
    }

    private static List<GbifOccurrence> Create(string species, string gbifClass, int count, int month, long firstKey) =>
        Enumerable.Range(0, count)
            .Select(i => new GbifOccurrence(firstKey + i, species, gbifClass, "Family", Latitude, Longitude, "Place", new DateOnly(2025, month, 10), "Dataset", "CC0_1_0", null))
            .ToList();
}
