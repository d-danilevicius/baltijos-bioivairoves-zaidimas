using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Project.Api.Entities;
using Project.IntegrationTests.Login;
using Xunit;

namespace Project.IntegrationTests.Security;

public class SecurityStampTests : IClassFixture<SessionApiFixture>
{
    private const string Password = "StrongPass123";

    private readonly SessionApiFixture _fixture;

    public SecurityStampTests(SessionApiFixture fixture)
    {
        _fixture = fixture;
    }

    private sealed record Session(HttpClient Client, LoginTestHelper Helper, string UserId, string CookieHeader);

    private HttpClient CreateClient() => _fixture.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://localhost")
    });

    private async Task<Session> LoginAsync(string role = RoleName.Student)
    {
        var client = CreateClient();
        var helper = new LoginTestHelper(_fixture, client);
        var email = LoginTestHelper.Unique("e") + "@example.com";
        var userId = await helper.CreateUserAsync(email, LoginTestHelper.Unique("u"), Password, role: role);
        var response = await helper.LoginAsync(email, Password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cookie = response.Headers.GetValues("Set-Cookie").Single(v => v.StartsWith(".AspNetCore.Identity.Application="));
        return new Session(client, helper, userId, cookie.Split(';')[0]);
    }

    private async Task WithUserAsync(string userId, Func<UserManager<ApplicationUser>, ApplicationUser, Task> action)
    {
        using var scope = _fixture.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        await action(userManager, (await userManager.FindByIdAsync(userId))!);
    }

    private Task ChangeStampAsync(string userId) =>
        WithUserAsync(userId, async (manager, user) => Assert.True((await manager.UpdateSecurityStampAsync(user)).Succeeded));

    private void Advance(TimeSpan span) => _fixture.TestTimeProvider.Advance(span);

    private static async Task<HttpStatusCode> MeAsync(HttpClient client) =>
        (await client.GetAsync("/api/auth/me")).StatusCode;

    private async Task<HttpStatusCode> MeWithCookieAsync(string cookieHeader)
    {
        var message = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        message.Headers.Add("Cookie", cookieHeader);
        return (await CreateClient().SendAsync(message)).StatusCode;
    }

    [Fact]
    public async Task Session_WhenTheStampChangedAndLessThanFiveMinutesPassed_IsStillAccepted()
    {
        var session = await LoginAsync();
        await ChangeStampAsync(session.UserId);
        Advance(new TimeSpan(0, 4, 59));

        Assert.Equal(HttpStatusCode.OK, await MeAsync(session.Client));
    }

    [Fact]
    public async Task Session_WhenTheStampChangedAndMoreThanFiveMinutesPassed_IsRejected()
    {
        var session = await LoginAsync();
        await ChangeStampAsync(session.UserId);
        Advance(new TimeSpan(0, 5, 1));

        Assert.Equal(HttpStatusCode.Unauthorized, await MeAsync(session.Client));
    }

    [Fact]
    public async Task Session_WithARequestEveryMinute_StillChecksTheStampAfterFiveMinutes()
    {
        var session = await LoginAsync();
        Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(HttpStatusCode.OK, await MeAsync(session.Client));
        await ChangeStampAsync(session.UserId);

        for (var minute = 2; minute <= 4; minute++)
        {
            Advance(TimeSpan.FromMinutes(1));
            Assert.Equal(HttpStatusCode.OK, await MeAsync(session.Client));
        }

        Advance(TimeSpan.FromMinutes(2));
        Assert.Equal(HttpStatusCode.Unauthorized, await MeAsync(session.Client));
    }

    [Fact]
    public async Task OldCookie_AfterLogout_IsRejectedAfterTheInterval()
    {
        var session = await LoginAsync();
        var logout = await session.Helper.LogoutWithTokenAsync(await session.Helper.GetCsrfTokenAsync());
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Advance(new TimeSpan(0, 5, 1));

        Assert.Equal(HttpStatusCode.Unauthorized, await MeWithCookieAsync(session.CookieHeader));
    }

    [Fact]
    public async Task OldCookie_AfterPasswordChange_IsRejectedAfterTheInterval()
    {
        var session = await LoginAsync();
        await WithUserAsync(session.UserId, async (manager, user) =>
            Assert.True((await manager.ChangePasswordAsync(user, Password, "NewStrongPass456")).Succeeded));
        Advance(new TimeSpan(0, 5, 1));

        Assert.Equal(HttpStatusCode.Unauthorized, await MeWithCookieAsync(session.CookieHeader));
    }

    [Fact]
    public async Task Session_AfterTheStampCheck_KeepsTheClaimsOfTheCurrentUser()
    {
        var session = await LoginAsync(RoleName.Teacher);
        var before = await session.Client.GetStringAsync("/api/auth/me");

        Advance(TimeSpan.FromMinutes(6));
        var response = await session.Client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(Normalize(before), Normalize(await response.Content.ReadAsStringAsync()));
        Assert.Equal(RoleName.Teacher, JsonDocument.Parse(before).RootElement.GetProperty("role").GetString());
    }

    private static string Normalize(string json) => JsonDocument.Parse(json).RootElement.GetRawText();
}
