using Project.Api.Entities;

namespace Project.Api.Integrations.Gbif;

public interface IGbifClient
{
    // Occurrences with coordinates in the months of the season, inside the square around the point
    Task<IReadOnlyList<GbifOccurrence>> SearchAsync(
        double latitude,
        double longitude,
        double radiusKm,
        Season season,
        CancellationToken cancellationToken);

    // The first Lithuanian vernacular name of the species, or null when GBIF has none
    Task<string?> GetLithuanianNameAsync(long speciesKey, CancellationToken cancellationToken);
}
