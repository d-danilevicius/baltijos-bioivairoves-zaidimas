using System.Net;
using System.Web;
using Microsoft.Extensions.Logging.Abstractions;
using Project.Api.Integrations.Gbif;
using Xunit;

namespace Project.UnitTests.Gbif;

public class GbifClientVernacularNameTests
{
    private const string WithLithuanianName = """
        { "results": [ { "vernacularName": "Great Tit", "language": "eng" }, { "vernacularName": "Didžioji zylė", "language": "lit" } ] }
        """;

    [Fact]
    public async Task GetLithuanianNameAsync_AsksForTheVernacularNamesOfTheSpecies()
    {
        var handler = FakeHttpMessageHandler.Returning(WithLithuanianName);
        var client = CreateClient(handler);

        await client.GetLithuanianNameAsync(5231190, CancellationToken.None);

        var request = Assert.Single(handler.Requests);
        Assert.Equal("https", request.RequestUri!.Scheme);
        Assert.EndsWith("/species/5231190/vernacularNames", request.RequestUri.AbsolutePath);
        Assert.Equal("200", HttpUtility.ParseQueryString(request.RequestUri.Query)["limit"]);
    }

    [Fact]
    public async Task GetLithuanianNameAsync_WithALithuanianName_ReturnsIt()
    {
        var client = CreateClient(FakeHttpMessageHandler.Returning(WithLithuanianName));

        var name = await client.GetLithuanianNameAsync(5231190, CancellationToken.None);

        Assert.Equal("Didžioji zylė", name);
    }

    [Fact]
    public async Task GetLithuanianNameAsync_WithoutALithuanianName_ReturnsNull()
    {
        var client = CreateClient(FakeHttpMessageHandler.Returning("""{ "results": [] }"""));

        Assert.Null(await client.GetLithuanianNameAsync(5231190, CancellationToken.None));
    }

    [Fact]
    public async Task GetLithuanianNameAsync_WhenGbifReturnsServerError_ThrowsGbifUnavailable()
    {
        var client = CreateClient(FakeHttpMessageHandler.Returning("{}", HttpStatusCode.InternalServerError));

        await Assert.ThrowsAsync<GbifUnavailableException>(() => client.GetLithuanianNameAsync(1, CancellationToken.None));
    }

    [Fact]
    public async Task GetLithuanianNameAsync_WhenNetworkFails_ThrowsGbifUnavailable()
    {
        var handler = new FakeHttpMessageHandler((_, _) => throw new HttpRequestException("network down"));
        var client = CreateClient(handler);

        await Assert.ThrowsAsync<GbifUnavailableException>(() => client.GetLithuanianNameAsync(1, CancellationToken.None));
    }

    [Fact]
    public async Task GetLithuanianNameAsync_WhenResponseIsNotValidJson_ThrowsGbifUnavailable()
    {
        var client = CreateClient(FakeHttpMessageHandler.Returning("not json"));

        await Assert.ThrowsAsync<GbifUnavailableException>(() => client.GetLithuanianNameAsync(1, CancellationToken.None));
    }

    [Fact]
    public async Task GetLithuanianNameAsync_WhenCallerCancels_ThrowsOperationCanceledNotGbifUnavailable()
    {
        using var cancellation = new CancellationTokenSource();
        var handler = new FakeHttpMessageHandler((_, token) =>
        {
            cancellation.Cancel();
            token.ThrowIfCancellationRequested();
            return Task.FromResult(new HttpResponseMessage());
        });
        var client = CreateClient(handler);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.GetLithuanianNameAsync(1, cancellation.Token));
    }

    private static GbifClient CreateClient(HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.gbif.org/v1/") };
        return new GbifClient(httpClient, NullLogger<GbifClient>.Instance);
    }
}
