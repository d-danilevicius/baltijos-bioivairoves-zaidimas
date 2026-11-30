using Project.Api.Integrations.Gbif;
using Xunit;

namespace Project.UnitTests.Gbif;

public class GbifOccurrenceParserTests
{
    [Fact]
    public void Parse_WithASpeciesKey_ReadsIt()
    {
        var json = Results("""{ "key": 1, "species": "Parus major", "speciesKey": 5231190 }""");

        var occurrence = Assert.Single(GbifOccurrenceParser.Parse(json));

        Assert.Equal(5231190, occurrence.SpeciesKey);
    }

    [Fact]
    public void Parse_WithoutASpeciesKey_ReturnsNull()
    {
        var occurrence = Assert.Single(GbifOccurrenceParser.Parse(Results("""{ "key": 1 }""")));

        Assert.Null(occurrence.SpeciesKey);
    }

    [Fact]
    public void Parse_WithAStillImage_ReadsTheAddressTheLicenceAndTheSourcePage()
    {
        var json = Results("""
            {
              "key": 1,
              "media": [
                {
                  "type": "StillImage",
                  "identifier": "https://photos.example.org/photos/1.jpg",
                  "license": "http://creativecommons.org/licenses/by-nc/4.0/",
                  "references": "https://example.org/photos/1",
                  "creator": "Jane Photographer",
                  "rightsHolder": "Some Owner"
                }
              ]
            }
            """);

        var photo = Assert.Single(Assert.Single(GbifOccurrenceParser.Parse(json)).Photos!);

        Assert.Equal("https://photos.example.org/photos/1.jpg", photo.Url);
        Assert.Equal("http://creativecommons.org/licenses/by-nc/4.0/", photo.License);
        Assert.Equal("https://example.org/photos/1", photo.SourceUrl);
        Assert.Equal("Jane Photographer", photo.Creator);
        Assert.Equal("Some Owner", photo.RightsHolder);
    }

    [Fact]
    public void Parse_WithOnlyARightsHolder_LeavesTheCreatorEmpty()
    {
        var json = Results("""
            {
              "key": 1,
              "media": [ { "type": "StillImage", "identifier": "https://photos.example.org/photos/1.jpg", "rightsHolder": "Some Owner" } ]
            }
            """);

        var photo = Assert.Single(Assert.Single(GbifOccurrenceParser.Parse(json)).Photos!);

        Assert.Null(photo.Creator);
        Assert.Equal("Some Owner", photo.RightsHolder);
    }

    [Fact]
    public void Parse_WithSeveralMediaItems_ReadsAllStillImagesInTheirOrder()
    {
        var json = Results("""
            {
              "key": 1,
              "media": [
                { "type": "Sound", "identifier": "https://photos.example.org/sound.mp3" },
                { "type": "StillImage", "identifier": "https://photos.example.org/first.jpg" },
                { "type": "StillImage", "identifier": "https://photos.example.org/second.jpg" }
              ]
            }
            """);

        var photos = Assert.Single(GbifOccurrenceParser.Parse(json)).Photos!;

        Assert.Equal(["https://photos.example.org/first.jpg", "https://photos.example.org/second.jpg"], photos.Select(p => p.Url));
    }

    [Fact]
    public void Parse_WhenTheStillImageHasNoAddress_SkipsIt()
    {
        var json = Results("""
            {
              "key": 1,
              "media": [
                { "type": "StillImage" },
                { "type": "StillImage", "identifier": "https://photos.example.org/second.jpg" }
              ]
            }
            """);

        var photo = Assert.Single(Assert.Single(GbifOccurrenceParser.Parse(json)).Photos!);

        Assert.Equal("https://photos.example.org/second.jpg", photo.Url);
    }

    [Theory]
    [InlineData("""{ "key": 1 }""")]
    [InlineData("""{ "key": 1, "media": [] }""")]
    [InlineData("""{ "key": 1, "media": [ { "type": "Sound", "identifier": "https://photos.example.org/a.mp3" } ] }""")]
    [InlineData("""{ "key": 1, "media": "none" }""")]
    public void Parse_WithoutAStillImage_ReturnsNoPhotos(string occurrence)
    {
        var result = Assert.Single(GbifOccurrenceParser.Parse(Results(occurrence)));

        Assert.Empty(result.Photos ?? []);
    }

    [Fact]
    public void GbifPhoto_HasTheAddressTheLicenceTheSourcePageTheCreatorAndTheRightsHolder()
    {
        // The title and the description of a photo can name the species, so they are never read;
        // the creator and the rights holder are read for the credit that the licence needs (FR-028)
        var properties = typeof(GbifPhoto).GetProperties().Select(p => p.Name).OrderBy(n => n);

        Assert.Equal(new[] { "Creator", "License", "RightsHolder", "SourceUrl", "Url" }, properties);
    }

    private static string Results(string occurrence) => $$"""{ "results": [ {{occurrence}} ] }""";
}
