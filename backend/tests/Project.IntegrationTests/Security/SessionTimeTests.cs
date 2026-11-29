using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Project.IntegrationTests.Login;
using Xunit;

namespace Project.IntegrationTests.Security;

public class SessionTimeTests : IClassFixture<SessionApiFixture>
{
    private const string Password = "StrongPass123";

    private readonly SessionApiFixture _fixture;

    public SessionTimeTests(SessionApiFixture fixture)
    {
        _fixture = fixture;
    }

    private (HttpClient Client, LoginTestHelper Helper) CreateClient()
    {
        var client = _fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
        return (client, new LoginTestHelper(_fixture, client));
    }

    private async Task<HttpClient> LoggedInClientAsync()
    {
        var (client, helper) = CreateClient();
        var email = LoginTestHelper.Unique("e") + "@example.com";
        await helper.CreateUserAsync(email, LoginTestHelper.Unique("u"), Password);
        var response = await helper.LoginAsync(email, Password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return client;
    }

    private void Advance(TimeSpan span) => _fixture.TestTimeProvider.Advance(span);

    private static async Task<HttpStatusCode> MeAsync(HttpClient client) =>
        (await client.GetAsync("/api/auth/me")).StatusCode;

    [Fact]
    public async Task Session_AfterFourteenMinutesWithoutRequests_IsValid()
    {
        var client = await LoggedInClientAsync();
        Advance(TimeSpan.FromMinutes(14));

        Assert.Equal(HttpStatusCode.OK, await MeAsync(client));
    }

    [Fact]
    public async Task Session_AfterSixteenMinutesWithoutRequests_IsRejected()
    {
        var client = await LoggedInClientAsync();
        Advance(TimeSpan.FromMinutes(16));

        Assert.Equal(HttpStatusCode.Unauthorized, await MeAsync(client));
    }

    [Fact]
    public async Task Session_WithRequestsAtMinutes0And4And18_IsRejectedBeforeTheThirdRequest()
    {
        var client = await LoggedInClientAsync();
        Advance(TimeSpan.FromMinutes(4));
        Assert.Equal(HttpStatusCode.OK, await MeAsync(client));

        Advance(TimeSpan.FromMinutes(14));

        Assert.Equal(HttpStatusCode.Unauthorized, await MeAsync(client));
    }

    [Fact]
    public async Task Session_WithRequestsAtMinutes0And4And14_IsValid()
    {
        var client = await LoggedInClientAsync();
        Advance(TimeSpan.FromMinutes(4));
        Assert.Equal(HttpStatusCode.OK, await MeAsync(client));

        Advance(TimeSpan.FromMinutes(10));

        Assert.Equal(HttpStatusCode.OK, await MeAsync(client));
    }

    [Fact]
    public async Task Session_WithGapsOfNineMinutesFiftyNineSeconds_StaysValid()
    {
        var client = await LoggedInClientAsync();
        var gap = new TimeSpan(0, 9, 59);

        for (var i = 0; i < 6; i++)
        {
            Advance(gap);
            Assert.Equal(HttpStatusCode.OK, await MeAsync(client));
        }
    }

    [Fact]
    public async Task Session_AfterAGapOfFifteenMinutesAndOneSecond_IsRejected()
    {
        var client = await LoggedInClientAsync();
        Advance(TimeSpan.FromMinutes(7));
        Assert.Equal(HttpStatusCode.OK, await MeAsync(client));

        Advance(new TimeSpan(0, 15, 1));

        Assert.Equal(HttpStatusCode.Unauthorized, await MeAsync(client));
    }

    [Fact]
    public async Task Session_OfAnActiveUser_IsValidJustBeforeTwoHoursAndRejectedAtTwoHours()
    {
        var client = await LoggedInClientAsync();
        for (var minute = 5; minute <= 115; minute += 5)
        {
            Advance(TimeSpan.FromMinutes(5));
            Assert.Equal(HttpStatusCode.OK, await MeAsync(client));
        }

        Advance(new TimeSpan(0, 4, 59));
        Assert.Equal(HttpStatusCode.OK, await MeAsync(client));

        Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(HttpStatusCode.Unauthorized, await MeAsync(client));
    }

    [Fact]
    public async Task Session_WithACookieWithoutTheStartTime_IsRejected()
    {
        var (client, helper) = CreateClient();
        var email = LoginTestHelper.Unique("e") + "@example.com";
        await helper.CreateUserAsync(email, LoginTestHelper.Unique("u"), Password);
        var signIn = await client.GetAsync($"{SessionApiFixture.SignInWithoutStartTimePath}?email={email}");
        Assert.Equal(HttpStatusCode.NoContent, signIn.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, await MeAsync(client));
    }

    [Fact]
    public async Task LoginCookie_IsHttpOnlySecureLaxWithoutDomainAndExpiry()
    {
        var (client, helper) = CreateClient();
        var email = LoginTestHelper.Unique("e") + "@example.com";
        await helper.CreateUserAsync(email, LoginTestHelper.Unique("u"), Password);

        var response = await helper.LoginAsync(email, Password);

        var cookie = response.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith(".AspNetCore.Identity.Application="));
        var lower = cookie.ToLowerInvariant();
        Assert.Contains("httponly", lower);
        Assert.Contains("secure", lower);
        Assert.Contains("samesite=lax", lower);
        Assert.DoesNotContain("domain=", lower);
        Assert.DoesNotContain("expires=", lower);
        Assert.DoesNotContain("max-age=", lower);
    }
}
