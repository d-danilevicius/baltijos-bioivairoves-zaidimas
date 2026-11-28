using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Project.Api.Services;
using Project.IntegrationTests.Registration;
using Xunit;

namespace Project.IntegrationTests.Security;

public class HealthAndConfigurationTests : IClassFixture<RegistrationApiFixture>
{
    private readonly RegistrationApiFixture _fixture;

    public HealthAndConfigurationTests(RegistrationApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static WebApplicationFactoryClientOptions Options(string host = "localhost") => new()
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://" + host)
    };

    private HttpClient CreateClient(string host = "localhost") => _fixture.CreateClient(Options(host));

    private HttpClient CreateClient(Action<IWebHostBuilder> configure, string host = "localhost") =>
        _fixture.WithWebHostBuilder(configure).CreateClient(Options(host));

    [Fact]
    public async Task GetHealth_WithoutASession_Returns200()
    {
        var response = await CreateClient().GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetReady_WhenTheDatabaseAnswers_Returns200WithOnlyTheStatus()
    {
        var response = await CreateClient().GetAsync("/api/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("""{"status":"ready"}""", (await response.Content.ReadAsStringAsync()).Replace(" ", ""));
    }

    [Fact]
    public async Task GetReady_WhenTheDatabaseDoesNotAnswer_Returns503WithoutDetailsAndLiveCheckStaysOk()
    {
        var client = CreateClient(builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<IReadinessService>();
            services.AddSingleton<IReadinessService>(new UnavailableReadiness());
        }));

        var ready = await client.GetAsync("/api/health/ready");
        var live = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
        Assert.Equal("""{"status":"unavailable"}""", (await ready.Content.ReadAsStringAsync()).Replace(" ", ""));
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
    }

    [Fact]
    public async Task Request_WithAHostThatIsNotInAllowedHosts_IsRejected()
    {
        Action<IWebHostBuilder> allowOneHost = builder => builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["AllowedHosts"] = "allowed.example" }));

        var allowed = await CreateClient(allowOneHost, "allowed.example").GetAsync("/api/health");
        var foreign = await CreateClient(allowOneHost, "evil.example").GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, foreign.StatusCode);
    }

    [Fact]
    public async Task Request_FromAnOriginThatIsNotListed_GetsNoCorsHeader()
    {
        var message = new HttpRequestMessage(HttpMethod.Get, "/api/health");
        message.Headers.Add("Origin", "https://evil.example");

        var response = await CreateClient().SendAsync(message);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task ApiResponses_HaveTheFourSecurityHeaders()
    {
        var response = await CreateClient().GetAsync("/api/health");

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Equal("default-src 'none'; frame-ancestors 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
    }

    [Fact]
    public async Task ResponsesOutsideApi_HaveNoContentSecurityPolicy()
    {
        var response = await CreateClient().GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Content-Security-Policy"));
    }

    [Fact]
    public async Task OpenApiDocument_DescribesTheReadyEndpointAndThe429Responses()
    {
        using var document = await GetDocumentAsync();
        var paths = document.RootElement.GetProperty("paths");

        Assert.True(paths.GetProperty("/api/health/ready").TryGetProperty("get", out var ready));
        Assert.True(ready.GetProperty("responses").TryGetProperty("503", out _));
        foreach (var path in new[] { "/api/auth/login", "/api/auth/register", "/api/classes/join" })
        {
            Assert.True(paths.GetProperty(path).GetProperty("post").GetProperty("responses").TryGetProperty("429", out _), $"429 is missing for {path}.");
        }
    }

    [Fact]
    public async Task OpenApiDocument_Documents401WithTheValidationProblemDetailsSchemaEverywhere()
    {
        using var document = await GetDocumentAsync();

        var checkedResponses = 0;
        foreach (var path in document.RootElement.GetProperty("paths").EnumerateObject())
        {
            foreach (var operation in path.Value.EnumerateObject())
            {
                if (!operation.Value.GetProperty("responses").TryGetProperty("401", out var response)) continue;

                var schema = response.GetProperty("content").EnumerateObject().First().Value.GetProperty("schema");
                Assert.EndsWith("/ValidationProblemDetails", schema.GetProperty("$ref").GetString());
                checkedResponses++;
            }
        }

        Assert.True(checkedResponses > 0);
    }

    private async Task<JsonDocument> GetDocumentAsync()
    {
        var response = await CreateClient().GetAsync("/openapi/v1.json");
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    private sealed class UnavailableReadiness : IReadinessService
    {
        public Task<bool> IsReadyAsync(CancellationToken cancellationToken) => Task.FromResult(false);
    }
}
