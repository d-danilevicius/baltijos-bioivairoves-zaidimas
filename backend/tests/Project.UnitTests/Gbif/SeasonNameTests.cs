using Project.Api.Entities;
using Project.Api.Services;
using Xunit;

namespace Project.UnitTests.Gbif;

public class SeasonNameTests
{
    [Theory]
    [InlineData(Season.Spring, "Pavasaris")]
    [InlineData(Season.Summer, "Vasara")]
    [InlineData(Season.Autumn, "Ruduo")]
    [InlineData(Season.Winter, "Žiema")]
    public void For_WithASeason_ReturnsTheLithuanianName(Season season, string expected)
    {
        Assert.Equal(expected, SeasonName.For(season));
    }

    [Theory]
    [InlineData(Season.Spring, "pavasarį")]
    [InlineData(Season.Summer, "vasarą")]
    [InlineData(Season.Autumn, "rudenį")]
    [InlineData(Season.Winter, "žiemą")]
    public void Accusative_WithASeason_ReturnsTheAccusativeForm(Season season, string expected)
    {
        Assert.Equal(expected, SeasonName.Accusative(season));
    }
}
