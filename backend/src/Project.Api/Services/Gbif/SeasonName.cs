using Project.Api.Entities;

namespace Project.Api.Services;

public static class SeasonName
{
    private static readonly Dictionary<Season, (string Nominative, string Genitive)> Names = new()
    {
        [Season.Spring] = ("Pavasaris", "pavasario"),
        [Season.Summer] = ("Vasara", "vasaros"),
        [Season.Autumn] = ("Ruduo", "rudens"),
        [Season.Winter] = ("Žiema", "žiemos")
    };

    public static string For(Season season) => Names[season].Nominative;

    public static string Genitive(Season season) => Names[season].Genitive;
}
