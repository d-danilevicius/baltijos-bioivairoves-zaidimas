using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Project.IntegrationTests.Login;
using Xunit;

namespace Project.IntegrationTests.Security;

public class DataProtectionTests : IClassFixture<DataProtectionApiFixture>
{
    private const string Password = "StrongPass123";

    private readonly DataProtectionApiFixture _fixture;

    public DataProtectionTests(DataProtectionApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static WebApplicationFactoryClientOptions ClientOptions => new()
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://localhost")
    };

    [Fact]
    public async Task SecondApplicationInstance_WithTheSameKeyFolder_AcceptsTheCookieOfTheFirst()
    {
        var firstClient = _fixture.CreateClient(ClientOptions);
        var helper = new LoginTestHelper(_fixture, firstClient);
        var email = LoginTestHelper.Unique("e") + "@example.com";
        await helper.CreateUserAsync(email, LoginTestHelper.Unique("u"), Password);
        var login = await helper.LoginAsync(email, Password);
        var cookie = login.Headers.GetValues("Set-Cookie").Single(v => v.StartsWith(".AspNetCore.Identity.Application=")).Split(';')[0];

        using var secondInstance = _fixture.WithWebHostBuilder(_ => { });
        var message = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        message.Headers.Add("Cookie", cookie);
        var response = await secondInstance.CreateClient(ClientOptions).SendAsync(message);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEmpty(Directory.GetFiles(_fixture.KeysPath, "*.xml"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("file")]
    public void Production_WithoutAUsableKeyFolder_DoesNotStart(string keysPathKind)
    {
        var keysPath = keysPathKind == "file" ? CreateFile() : string.Empty;

        var exception = Record.Exception(() =>
        {
            using var production = _fixture.WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Production");
                builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                    new System.Collections.Generic.Dictionary<string, string?>
                    {
                        ["DataProtection:KeysPath"] = keysPath,
                        ["AllowedHosts"] = "localhost"
                    }));
            });
            production.CreateClient(ClientOptions);
        });

        Assert.NotNull(exception);
        Assert.Contains("DataProtection:KeysPath", exception!.ToString());
    }

    private static string CreateFile()
    {
        var path = Path.Combine(Path.GetTempPath(), "dp-file-" + Guid.NewGuid().ToString("N"));
        File.WriteAllText(path, "not a folder");
        return path;
    }
}
