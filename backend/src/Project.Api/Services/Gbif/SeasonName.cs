using Project.Api.Entities;

namespace Project.Api.Services;

public static class SeasonName
{
    private static readonly Dictionary<Season, (string Nominative, string Accusative)> Names = new()
    {
        [Season.Spring] = ("Pavasaris", "pavasarį"),
        [Season.Summer] = ("Vasara", "vasarą"),
        [Season.Autumn] = ("Ruduo", "rudenį"),
        [Season.Winter] = ("Žiema", "žiemą")
    };

    public static string For(Season season) => Names[season].Nominative;

    public static string Accusative(Season season) => Names[season].Accusative;
}
