namespace Project.Api.Services;

public static class LithuanianText
{
    private static readonly string[] MonthsGenitive =
    [
        "sausio", "vasario", "kovo", "balandžio", "gegužės", "birželio",
        "liepos", "rugpjūčio", "rugsėjo", "spalio", "lapkričio", "gruodžio"
    ];

    // 2026-07-24 becomes "2026 m. liepos 24 d."
    public static string Date(DateOnly date) => $"{date.Year} m. {MonthsGenitive[date.Month - 1]} {date.Day} d.";

    // "1 stebėjimas", "2 stebėjimai", "10 stebėjimų"
    public static string Observations(int count) => $"{count} {ObservationWord(count)}";

    private static string ObservationWord(int count)
    {
        var lastDigit = count % 10;
        var lastTwoDigits = count % 100;

        if (lastDigit == 1 && lastTwoDigits != 11)
        {
            return "stebėjimas";
        }

        return lastDigit == 0 || lastTwoDigits is >= 11 and <= 19 ? "stebėjimų" : "stebėjimai";
    }
}
