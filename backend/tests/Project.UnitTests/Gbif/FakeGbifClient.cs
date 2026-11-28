using Project.Api.Entities;
using Project.Api.Integrations.Gbif;

namespace Project.UnitTests.Gbif;

internal sealed class FakeGbifClient : IGbifClient
{
    private readonly Dictionary<Season, IReadOnlyList<GbifOccurrence>> _bySeason = new();

    public int Calls { get; private set; }

    public bool Fails { get; set; }

    // How long each GBIF request takes; the delay stops when the token is cancelled
    public TimeSpan Delay { get; set; }

    // Runs while GBIF "answers"; used to simulate another request that finishes first
    public Func<Task>? OnSearch { get; set; }

    // Lithuanian names by GBIF species key; a key that is not listed has no Lithuanian name
    public Dictionary<long, string> Names { get; } = new();

    // The species keys the name requests were made for, in order
    public List<long> NameCalls { get; } = new();

    public bool NamesFail { get; set; }

    // How long each name request takes; the delay stops when the token is cancelled
    public TimeSpan NameDelay { get; set; }

    public FakeGbifClient With(Season season, IEnumerable<GbifOccurrence> occurrences)
    {
        _bySeason[season] = occurrences.ToList();
        return this;
    }

    public async Task<IReadOnlyList<GbifOccurrence>> SearchAsync(
        double latitude,
        double longitude,
        double radiusKm,
        Season season,
        CancellationToken cancellationToken)
    {
        Calls++;
        if (Delay > TimeSpan.Zero)
        {
            await Task.Delay(Delay, cancellationToken);
        }

        if (OnSearch is not null)
        {
            await OnSearch();
        }

        if (Fails)
        {
            throw new GbifUnavailableException("GBIF is not available.");
        }

        return _bySeason.TryGetValue(season, out var occurrences) ? occurrences : Array.Empty<GbifOccurrence>();
    }

    public async Task<string?> GetLithuanianNameAsync(long speciesKey, CancellationToken cancellationToken)
    {
        NameCalls.Add(speciesKey);
        cancellationToken.ThrowIfCancellationRequested();
        if (NameDelay > TimeSpan.Zero)
        {
            await Task.Delay(NameDelay, cancellationToken);
        }

        if (NamesFail)
        {
            throw new GbifUnavailableException("GBIF is not available.");
        }

        return Names.GetValueOrDefault(speciesKey);
    }
}
