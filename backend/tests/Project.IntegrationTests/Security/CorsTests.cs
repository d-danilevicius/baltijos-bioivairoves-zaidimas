using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Project.IntegrationTests.Registration;
using Xunit;

namespace Project.IntegrationTests.Security;

public sealed class CorsTests : IClassFixture<RegistrationApiFixture>, IDisposable
{
    private const string CorsHeader = "Access-Control-Allow-Origin";
    private const string ViteDevelopmentOrigin = "http://localhost:5173";

    private readonly RegistrationApiFixture _fixture;
    private readonly string _keysPath = Path.Combine(Path.GetTempPath(), "cors-keys-" + Guid.NewGuid().ToString("N"));

    public CorsTests(RegistrationApiFixture fixture)
    {
        _fixture = fixture;
    }

    public void Dispose()
    {
        if (Directory.Exists(_keysPath))
        {
            Directory.Delete(_keysPath, recursive: true);
        }
    }

    [Theory]
    [InlineData("https://evil.example")]
    [InlineData(ViteDevelopmentOrigin)]
    public async Task Request_InProductionWithTheDefaultConfiguration_GetsNoCorsHeader(string origin)
    {
        var client = CreateClient("Production");

        var response = await SendHealthRequestAsync(client, origin);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains(CorsHeader));
    }

    [Fact]
    public async Task Request_InProductionFromAConfiguredOrigin_GetsTheCorsHeader()
    {
        var client = CreateClient("Production", new Dictionary<string, string?>
        {
            ["Cors:AllowedOrigins:0"] = "https://allowed.example"
        });

        var response = await SendHealthRequestAsync(client, "https://allowed.example");

        Assert.Equal("https://allowed.example", Assert.Single(response.Headers.GetValues(CorsHeader)));
    }

    [Fact]
    public async Task Request_InDevelopmentFromTheViteOrigin_IsProcessedWithoutACorsHeader()
    {
        var client = CreateClient("Development");

        var response = await SendHealthRequestAsync(client, ViteDevelopmentOrigin);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains(CorsHeader));
    }

    private static Task<HttpResponseMessage> SendHealthRequestAsync(HttpClient client, string origin)
    {
        var message = new HttpRequestMessage(HttpMethod.Get, "/api/health");
        message.Headers.Add("Origin", origin);
        return client.SendAsync(message);
    }

    private HttpClient CreateClient(string environment, Dictionary<string, string?>? settings = null)
    {
        var values = settings ?? new Dictionary<string, string?>();
        values["DataProtection:KeysPath"] = _keysPath;
        values["AllowedHosts"] = "localhost";

        return _fixture
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment(environment);
                // UseSetting is read by the top-level code of Program.cs, ConfigureAppConfiguration is not
                foreach (var (key, value) in values)
                {
                    builder.UseSetting(key, value);
                }
            })
            .CreateClient(new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
                BaseAddress = new Uri("https://localhost")
            });
    }
}
