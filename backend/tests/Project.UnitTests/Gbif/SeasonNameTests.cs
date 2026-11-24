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
    [InlineData(Season.Spring, "pavasario")]
    [InlineData(Season.Summer, "vasaros")]
    [InlineData(Season.Autumn, "rudens")]
    [InlineData(Season.Winter, "žiemos")]
    public void Genitive_WithASeason_ReturnsTheGenitiveForm(Season season, string expected)
    {
        Assert.Equal(expected, SeasonName.Genitive(season));
    }
}
