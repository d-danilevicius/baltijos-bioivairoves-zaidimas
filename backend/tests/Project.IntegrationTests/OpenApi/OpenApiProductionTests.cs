using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Project.IntegrationTests.Registration;
using Xunit;

namespace Project.IntegrationTests.OpenApi;

public class OpenApiProductionTests : IClassFixture<RegistrationApiFixture>
{
    private readonly RegistrationApiFixture _fixture;
    private readonly string _keysPath = Path.Combine(Path.GetTempPath(), "openapi-keys-" + Guid.NewGuid().ToString("N"));

    public OpenApiProductionTests(RegistrationApiFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task GetOpenApiDocument_InProduction_ReturnsNotFound()
    {
        var client = CreateProductionClient();

        var response = await client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetDocumentationPage_InProduction_ReturnsNotFound()
    {
        var client = CreateProductionClient();

        var response = await client.GetAsync("/scalar");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private HttpClient CreateProductionClient()
    {
        return _fixture
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Production");
                builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["DataProtection:KeysPath"] = _keysPath,
                        ["AllowedHosts"] = "localhost"
                    }));
            })
            .CreateClient(new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
                BaseAddress = new Uri("https://localhost")
            });
    }
}
