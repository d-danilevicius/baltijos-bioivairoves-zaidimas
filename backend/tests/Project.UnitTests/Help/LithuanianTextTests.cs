using Project.Api.Services;
using Xunit;

namespace Project.UnitTests.Help;

public class LithuanianTextTests
{
    [Theory]
    [InlineData(2026, 1, 5, "2026 m. sausio 5 d.")]
    [InlineData(2026, 5, 31, "2026 m. gegužės 31 d.")]
    [InlineData(2026, 7, 24, "2026 m. liepos 24 d.")]
    [InlineData(2025, 12, 1, "2025 m. gruodžio 1 d.")]
    public void Date_WithADate_ReturnsTheDateInLithuanianWords(int year, int month, int day, string expected)
    {
        var text = LithuanianText.Date(new DateOnly(year, month, day));

        Assert.Equal(expected, text);
    }

    [Theory]
    [InlineData(0, "0 stebėjimų")]
    [InlineData(1, "1 stebėjimas")]
    [InlineData(2, "2 stebėjimai")]
    [InlineData(9, "9 stebėjimai")]
    [InlineData(10, "10 stebėjimų")]
    [InlineData(11, "11 stebėjimų")]
    [InlineData(19, "19 stebėjimų")]
    [InlineData(20, "20 stebėjimų")]
    [InlineData(21, "21 stebėjimas")]
    [InlineData(22, "22 stebėjimai")]
    public void Observations_WithANumber_ReturnsTheNumberAndTheCorrectForm(int count, string expected)
    {
        Assert.Equal(expected, LithuanianText.Observations(count));
    }
}
