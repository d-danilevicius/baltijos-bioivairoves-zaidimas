using System.Text.Json;

namespace Project.Api.Integrations.Gbif;

public static class GbifVernacularNameParser
{
    private const string Lithuanian = "lit";

    // The first non-empty Lithuanian name, or null when GBIF has none
    public static string? FindLithuanian(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException("The GBIF response has no results array.");
        }

        return results.EnumerateArray()
            .Where(item => string.Equals(ReadString(item, "language"), Lithuanian, StringComparison.OrdinalIgnoreCase))
            .Select(item => ReadString(item, "vernacularName")?.Trim())
            .FirstOrDefault(name => !string.IsNullOrEmpty(name));
    }

    private static string? ReadString(JsonElement item, string name) =>
        item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
