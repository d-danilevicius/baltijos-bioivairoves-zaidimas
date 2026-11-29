using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Project.Api.Data;
using Project.IntegrationTests.Login;
using Xunit;

namespace Project.IntegrationTests.Registration;

public sealed class RegistrationInviteTests : IClassFixture<RegistrationApiFixture>, IDisposable
{
    private const string InviteCode = "beta-invite-code-7391";
    private const string Password = "StrongPass123";

    private readonly RegistrationApiFixture _fixture;
    private readonly string _keysPath = Path.Combine(Path.GetTempPath(), "invite-keys-" + Guid.NewGuid().ToString("N"));
    private readonly List<string> _logs = new();

    public RegistrationInviteTests(RegistrationApiFixture fixture)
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

    private static string Unique(string prefix) => prefix + Guid.NewGuid().ToString("N").Substring(0, 12);

    private static object CreateBody(string email, string? inviteCode, bool? adultConfirmed) => new
    {
        email,
        userName = Unique("u"),
        password = Password,
        role = "Student",
        inviteCode,
        adultConfirmed
    };

    private HttpClient CreateProductionClient(string? configuredCode)
    {
        return _fixture
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Production");
                builder.UseSetting("DataProtection:KeysPath", _keysPath);
                builder.UseSetting("AllowedHosts", "localhost");
                if (configuredCode is not null)
                {
                    builder.UseSetting("Registration:InviteCode", configuredCode);
                }
                builder.ConfigureServices(services =>
                    services.AddLogging(b => b.AddProvider(new InMemoryLoggerProvider(_logs))));
            })
            .CreateClient(new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
                BaseAddress = new Uri("https://localhost")
            });
    }

    private async Task<bool> UserExistsAsync(string email)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(_fixture.ConnectionString).Options;
        using var db = new ApplicationDbContext(options);
        return await db.Users.AnyAsync(u => u.NormalizedEmail == email.ToUpperInvariant());
    }

    [Fact]
    public async Task Post_Register_WithTheCorrectCodeAndConfirmation_Returns201()
    {
        var client = CreateProductionClient(InviteCode);
        var email = Unique("e") + "@example.com";

        var response = await client.PostAsJsonAsync("/api/auth/register", CreateBody(email, InviteCode, true));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.True(await UserExistsAsync(email));
    }

    [Theory]
    [InlineData("wrong-code")]
    [InlineData("")]
    [InlineData(null)]
    public async Task Post_Register_WithAWrongOrMissingCode_Returns400AndCreatesNoUser(string? requestCode)
    {
        var client = CreateProductionClient(InviteCode);
        var email = Unique("e") + "@example.com";

        var response = await client.PostAsJsonAsync("/api/auth/register", CreateBody(email, requestCode, true));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("inviteCode", await response.Content.ReadAsStringAsync());
        Assert.False(await UserExistsAsync(email));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task Post_Register_WithoutTheAdultConfirmation_Returns400AndCreatesNoUser(bool? adultConfirmed)
    {
        var client = CreateProductionClient(InviteCode);
        var email = Unique("e") + "@example.com";

        var response = await client.PostAsJsonAsync("/api/auth/register", CreateBody(email, InviteCode, adultConfirmed));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("adultConfirmed", await response.Content.ReadAsStringAsync());
        Assert.False(await UserExistsAsync(email));
    }

    [Fact]
    public async Task Post_Register_InProductionWithoutAConfiguredCode_IsClosedAndExistingUsersStillLogIn()
    {
        var existingEmail = Unique("e") + "@example.com";
        var openClient = _fixture.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var created = await openClient.PostAsJsonAsync("/api/auth/register",
            new { email = existingEmail, userName = Unique("u"), password = Password, role = "Student" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var client = CreateProductionClient(configuredCode: null);
        var newEmail = Unique("e") + "@example.com";

        var closed = await client.PostAsJsonAsync("/api/auth/register", CreateBody(newEmail, InviteCode, true));
        var login = await client.PostAsJsonAsync("/api/auth/login", new { email = existingEmail, password = Password });

        Assert.Equal(HttpStatusCode.BadRequest, closed.StatusCode);
        Assert.Contains("Closed", await closed.Content.ReadAsStringAsync());
        Assert.False(await UserExistsAsync(newEmail));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task Post_Register_WithAnExistingEmailAndNoCode_DoesNotRevealTheEmail()
    {
        var existingEmail = Unique("e") + "@example.com";
        var openClient = _fixture.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await openClient.PostAsJsonAsync("/api/auth/register",
            new { email = existingEmail, userName = Unique("u"), password = Password, role = "Student" });
        var client = CreateProductionClient(InviteCode);

        var response = await client.PostAsJsonAsync("/api/auth/register", CreateBody(existingEmail, null, true));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain("AlreadyRegistered", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Post_Register_WithAWrongCode_DoesNotPutAnyCodeInTheAnswerOrTheLogs()
    {
        var client = CreateProductionClient(InviteCode);
        var wrongCode = "almost-" + InviteCode;

        var response = await client.PostAsJsonAsync("/api/auth/register", CreateBody(Unique("e") + "@example.com", wrongCode, true));
        var body = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain(InviteCode, body);
        lock (_logs)
        {
            Assert.DoesNotContain(_logs, message => message.Contains(InviteCode));
        }
    }

    [Fact]
    public async Task Post_Register_InDevelopmentWithoutAConfiguredCode_StaysOpen()
    {
        var client = _fixture.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var email = Unique("e") + "@example.com";

        var response = await client.PostAsJsonAsync("/api/auth/register",
            new { email, userName = Unique("u"), password = Password, role = "Teacher" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.True(await UserExistsAsync(email));
    }
}
