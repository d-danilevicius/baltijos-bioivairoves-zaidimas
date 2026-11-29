using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Project.Api.Data;
using Project.Api.Entities;
using Project.Api.Integrations.Gbif;
using Project.IntegrationTests.Classes;

namespace Project.IntegrationTests.Gbif;

public class GbifHelpDataEndpointTests : IClassFixture<GbifApiFixture>
{
    private static readonly object ValidBody = new { latitude = 55.0, longitude = 24.0, season = "Summer" };

    private readonly GbifApiFixture _fixture;

    public GbifHelpDataEndpointTests(GbifApiFixture fixture)
    {
        _fixture = fixture;
        _fixture.Gbif.Reset();
    }

    private string AllowedPhotoHost =>
        _fixture.Services.GetRequiredService<IOptions<GbifOptions>>().Value.PhotoHosts[0];

    private async Task<(ClassTestClient Teacher, string ClassId)> CreateTeacherWithClassAsync()
    {
        var teacher = await ClassTestClient.LoginAsync(_fixture, RoleName.Teacher);
        return (teacher, await teacher.CreateAndGetIdAsync("7a"));
    }

    private async Task<List<Observation>> ReadObservationsAsync(string classId)
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var id = Guid.Parse(classId);
        return await db.Observations.AsNoTracking().Where(o => o.ClassId == id).ToListAsync();
    }

    [Fact]
    public async Task PostGbifTasks_StoresTheLithuanianNameAndThePhotoOnTheObservationsOfTheSpecies()
    {
        _fixture.Gbif.UseEnoughObservations();
        _fixture.Gbif.AddHelpData(AllowedPhotoHost);
        var (teacher, classId) = await CreateTeacherWithClassAsync();

        var response = await teacher.CreateGbifTasksAsync(classId, ValidBody);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var observations = await ReadObservationsAsync(classId);
        var tits = observations.Where(o => o.Species == "Parus major").ToList();
        Assert.NotEmpty(tits);
        Assert.All(tits, o => Assert.Equal("Didžioji zylė", o.LithuanianName));
        Assert.All(observations, o =>
        {
            Assert.NotNull(o.SpeciesKey);
            Assert.StartsWith($"https://{AllowedPhotoHost}/photos/", o.PhotoUrl);
            Assert.Equal("CC BY-NC 4.0", o.PhotoLicense);
            Assert.Equal("Jane Photographer", o.PhotoCreator);
            Assert.Equal("Some Owner", o.PhotoRightsHolder);
        });
        Assert.DoesNotContain(observations.Where(o => o.Species != "Parus major"), o => o.LithuanianName is not null);
    }

    [Fact]
    public async Task PostGbifTasks_WhenTheNameRequestsFail_StillReturns201WithoutNames()
    {
        _fixture.Gbif.UseEnoughObservations();
        _fixture.Gbif.AddHelpData(AllowedPhotoHost);
        _fixture.Gbif.NamesFail = true;
        var (teacher, classId) = await CreateTeacherWithClassAsync();

        var response = await teacher.CreateGbifTasksAsync(classId, ValidBody);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.DoesNotContain(await ReadObservationsAsync(classId), o => o.LithuanianName is not null);
    }

    [Fact]
    public async Task PostGbifTasks_WithPhotosFromANotAllowedHost_StoresTheObservationsWithoutPhotos()
    {
        _fixture.Gbif.UseEnoughObservations();
        _fixture.Gbif.AddHelpData("not-allowed.example.com");
        var (teacher, classId) = await CreateTeacherWithClassAsync();

        var response = await teacher.CreateGbifTasksAsync(classId, ValidBody);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var observations = await ReadObservationsAsync(classId);
        Assert.Equal(22, observations.Count);
        Assert.All(observations, o => Assert.Null(o.PhotoUrl));
    }

    [Theory]
    [InlineData("http://creativecommons.org/licenses/by/4.0/")]
    [InlineData("http://creativecommons.org/licenses/by-nc/4.0/")]
    public async Task PostGbifTasks_WithPhotosWithoutACreatorAndALicenceThatNeedsOne_StoresTheObservationsWithoutPhotos(string licence)
    {
        _fixture.Gbif.UseEnoughObservations();
        _fixture.Gbif.AddHelpData(AllowedPhotoHost, licence, creator: null, rightsHolder: "Some Owner");
        var (teacher, classId) = await CreateTeacherWithClassAsync();

        var response = await teacher.CreateGbifTasksAsync(classId, ValidBody);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var observations = await ReadObservationsAsync(classId);
        Assert.Equal(22, observations.Count);
        Assert.All(observations, o => Assert.Null(o.PhotoUrl));
    }

    [Fact]
    public async Task PostGbifTasks_WithCc0PhotosWithoutACreator_StoresThePhotos()
    {
        _fixture.Gbif.UseEnoughObservations();
        _fixture.Gbif.AddHelpData(AllowedPhotoHost, "http://creativecommons.org/publicdomain/zero/1.0/", creator: null, rightsHolder: null);
        var (teacher, classId) = await CreateTeacherWithClassAsync();

        var response = await teacher.CreateGbifTasksAsync(classId, ValidBody);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var observations = await ReadObservationsAsync(classId);
        Assert.All(observations, o =>
        {
            Assert.NotNull(o.PhotoUrl);
            Assert.Null(o.PhotoCreator);
        });
    }
}
