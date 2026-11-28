using System.Text.Json;
using Project.Api.Integrations.Gbif;
using Xunit;

namespace Project.UnitTests.Gbif;

public class GbifVernacularNameParserTests
{
    [Fact]
    public void FindLithuanian_WithALithuanianName_ReturnsIt()
    {
        var json = Names(("eng", "Great Tit"), ("lit", "Didžioji zylė"), ("deu", "Kohlmeise"));

        Assert.Equal("Didžioji zylė", GbifVernacularNameParser.FindLithuanian(json));
    }

    [Fact]
    public void FindLithuanian_WithSeveralLithuanianNames_ReturnsTheFirstOne()
    {
        var json = Names(("lit", "Didžioji zylė"), ("lit", "Zylė"));

        Assert.Equal("Didžioji zylė", GbifVernacularNameParser.FindLithuanian(json));
    }

    [Fact]
    public void FindLithuanian_WithTheLanguageInOtherLetterCase_ReturnsTheName()
    {
        Assert.Equal("Zylė", GbifVernacularNameParser.FindLithuanian(Names(("LIT", "Zylė"))));
    }

    [Fact]
    public void FindLithuanian_WithSpacesAroundTheName_ReturnsTheTrimmedName()
    {
        Assert.Equal("Zylė", GbifVernacularNameParser.FindLithuanian(Names(("lit", "  Zylė "))));
    }

    [Theory]
    [InlineData("eng", "Great Tit")]
    [InlineData("lit", "")]
    [InlineData("lit", "   ")]
    public void FindLithuanian_WithoutAUsableLithuanianName_ReturnsNull(string language, string name)
    {
        Assert.Null(GbifVernacularNameParser.FindLithuanian(Names((language, name))));
    }

    [Fact]
    public void FindLithuanian_WithNoResults_ReturnsNull()
    {
        Assert.Null(GbifVernacularNameParser.FindLithuanian("""{ "results": [] }"""));
    }

    [Fact]
    public void FindLithuanian_WithoutAResultsArray_ThrowsJsonException()
    {
        Assert.Throws<JsonException>(() => GbifVernacularNameParser.FindLithuanian("{}"));
    }

    private static string Names(params (string Language, string Name)[] names)
    {
        var items = names.Select(n => $$"""{ "vernacularName": "{{n.Name}}", "language": "{{n.Language}}" }""");
        return $$"""{ "results": [ {{string.Join(",", items)}} ] }""";
    }
}
