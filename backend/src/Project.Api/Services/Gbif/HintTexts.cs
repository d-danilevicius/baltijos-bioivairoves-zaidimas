namespace Project.Api.Services;

// The Lithuanian texts of the help (FR-062)
public static class HintTexts
{
    public const string SpeciesGroup = "Pagalvok, ar ši rūšis skraido, auga, šliaužia ar plaukioja, ir kokiai grupei tokie organizmai priklauso.";
    public const string CommonSpecies = "Suskaičiuok, kiek kartų pasikartoja kiekviena rūšis.";
    public const string SeasonalComparison = "Palygink, kiek kartų ši rūšis pastebėta kiekvieną sezoną.";
    public const string MonthFallback = "Pagalvok, kuriuo metų laiku ir kuriuo mėnesiu galima pamatyti šią rūšį.";

    public const string NameLabel = "Lietuviškas pavadinimas";
    public const string FamilyLabel = "Šeima";
    public const string PlaceLabel = "Vieta";
    public const string DateLabel = "Stebėjimo data";
    public const string HintLabel = "Užuomina";

    private static readonly string[] MonthPositions = ["pradžioje", "viduryje", "pabaigoje"];

    // The place of the month in its season: the first month is the beginning, the second the middle, the third the end
    public static string MonthPosition(int positionInSeason) => MonthPositions[positionInSeason];
}
