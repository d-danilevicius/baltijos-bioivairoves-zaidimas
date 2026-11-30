using Project.Api.Entities;
using Project.Api.Integrations.Gbif;
using Project.Api.Services;
using Xunit;

namespace Project.UnitTests.Gbif;

public class SuitableOccurrenceTests
{
    [Fact]
    public void ToObservation_CopiesTheOccurrenceForTheClassAndTheSeason()
    {
        var classId = Guid.NewGuid();
        var occurrence = new SuitableOccurrence(
            55, "Parus major", 55.1, 24.2, "Aves", "Paridae", "Panevezys",
            new DateOnly(2025, 6, 15), "iNaturalist", "CC0_1_0", "VU");

        var observation = occurrence.ToObservation(classId, Season.Summer);

        Assert.NotEqual(Guid.Empty, observation.Id);
        Assert.Equal(classId, observation.ClassId);
        Assert.Equal(Season.Summer, observation.Season);
        Assert.Equal(55, observation.GbifKey);
        Assert.Equal("Parus major", observation.Species);
        Assert.Equal(55.1, observation.Latitude);
        Assert.Equal(24.2, observation.Longitude);
        Assert.Equal("Aves", observation.GbifClass);
        Assert.Equal("Paridae", observation.Family);
        Assert.Equal("Panevezys", observation.Locality);
        Assert.Equal(new DateOnly(2025, 6, 15), observation.ObservedOn);
        Assert.Equal("iNaturalist", observation.DatasetName);
        Assert.Equal("CC0_1_0", observation.License);
        Assert.Equal("VU", observation.IucnCategory);
    }

    [Fact]
    public void ToObservation_CopiesTheSpeciesKey()
    {
        var occurrence = CreateOccurrence() with { SpeciesKey = 5231190 };

        var observation = occurrence.ToObservation(Guid.NewGuid(), Season.Summer);

        Assert.Equal(5231190, observation.SpeciesKey);
    }

    [Fact]
    public void ToObservation_WithAnApprovedPhoto_StoresThePhoto()
    {
        var photo = new GbifPhoto("https://photos.example.org/1.jpg", "CC BY-NC 4.0", "https://example.org/photos/1", "Jane Photographer", "Some Owner");

        var observation = CreateOccurrence().ToObservation(Guid.NewGuid(), Season.Summer, photo);

        Assert.Equal("https://photos.example.org/1.jpg", observation.PhotoUrl);
        Assert.Equal("CC BY-NC 4.0", observation.PhotoLicense);
        Assert.Equal("https://example.org/photos/1", observation.PhotoSourceUrl);
        Assert.Equal("Jane Photographer", observation.PhotoCreator);
        Assert.Equal("Some Owner", observation.PhotoRightsHolder);
    }

    [Fact]
    public void ToObservation_WithoutAnApprovedPhoto_StoresNoPhotoAndNoLithuanianName()
    {
        var observation = CreateOccurrence().ToObservation(Guid.NewGuid(), Season.Summer);

        Assert.Null(observation.PhotoUrl);
        Assert.Null(observation.PhotoLicense);
        Assert.Null(observation.PhotoSourceUrl);
        Assert.Null(observation.PhotoCreator);
        Assert.Null(observation.PhotoRightsHolder);
        Assert.Null(observation.LithuanianName);
    }

    private static SuitableOccurrence CreateOccurrence() => new(
        55, "Parus major", 55.1, 24.2, "Aves", "Paridae", "Panevezys",
        new DateOnly(2025, 6, 15), "iNaturalist", "CC0_1_0", null);
}
