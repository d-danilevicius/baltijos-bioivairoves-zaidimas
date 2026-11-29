using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Project.IntegrationTests.Security;

public class RequestLimitTests : IClassFixture<RequestLimitApiFixture>
{
    private readonly RequestLimitApiFixture _fixture;

    public RequestLimitTests(RequestLimitApiFixture fixture)
    {
        _fixture = fixture;
    }

    private HttpClient CreateClient(string? address = null)
    {
        var client = _fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
        client.DefaultRequestHeaders.Add(RequestLimitApiFixture.ClientAddressHeader, address ?? _fixture.NewClientAddress());
        return client;
    }

    private static Task<HttpResponseMessage> Login(HttpClient client) =>
        client.PostAsJsonAsync("/api/auth/login", new { email = "nobody@example.com", password = "WrongPass!1" });

    private static Task<HttpResponseMessage> Register(HttpClient client) =>
        client.PostAsJsonAsync("/api/auth/register", new { });

    private static Task<HttpResponseMessage> Join(HttpClient client) =>
        client.PostAsJsonAsync("/api/classes/join", new { code = "AAAAAA" });

    private static async Task AssertNotLimitedAsync(Func<HttpClient, Task<HttpResponseMessage>> send, HttpClient client, int count)
    {
        for (var i = 1; i <= count; i++)
        {
            var response = await send(client);
            Assert.NotEqual(HttpStatusCode.TooManyRequests, response.StatusCode);
        }
    }

    private static async Task AssertLimitedAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.NotNull(response.Headers.RetryAfter?.Delta);
        Assert.True(response.Headers.RetryAfter!.Delta > TimeSpan.Zero);
        Assert.Contains("TooManyRequests", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Login_AfterFiveRequestsInAMinute_Returns429WithRetryAfter()
    {
        var client = CreateClient();

        await AssertNotLimitedAsync(Login, client, RequestLimitApiFixture.LoginLimit);

        await AssertLimitedAsync(await Login(client));
    }

    [Fact]
    public async Task Register_AfterFourRequestsInAMinute_Returns429WithRetryAfter()
    {
        var client = CreateClient();

        await AssertNotLimitedAsync(Register, client, RequestLimitApiFixture.RegisterLimit);

        await AssertLimitedAsync(await Register(client));
    }

    [Fact]
    public async Task JoinClass_AfterThreeRequestsInAMinute_Returns429WithRetryAfter()
    {
        var client = CreateClient();

        await AssertNotLimitedAsync(Join, client, RequestLimitApiFixture.JoinLimit);

        await AssertLimitedAsync(await Join(client));
    }

    [Fact]
    public async Task Counters_AreSeparatePerEndpoint()
    {
        var client = CreateClient();
        await AssertNotLimitedAsync(Login, client, RequestLimitApiFixture.LoginLimit);
        await AssertLimitedAsync(await Login(client));

        await AssertNotLimitedAsync(Register, client, RequestLimitApiFixture.RegisterLimit);
        await AssertNotLimitedAsync(Join, client, RequestLimitApiFixture.JoinLimit);
    }

    [Fact]
    public async Task Counters_AreSeparatePerClientAddress()
    {
        var first = CreateClient();
        var second = CreateClient();
        await AssertNotLimitedAsync(Login, first, RequestLimitApiFixture.LoginLimit);
        await AssertLimitedAsync(await Login(first));

        await AssertNotLimitedAsync(Login, second, RequestLimitApiFixture.LoginLimit);
    }

    [Fact]
    public async Task OtherEndpoints_HaveNoRequestLimit()
    {
        var client = CreateClient();

        await AssertNotLimitedAsync(c => c.GetAsync("/api/health"), client, 20);
        await AssertNotLimitedAsync(c => c.GetAsync("/api/auth/csrf"), client, 20);
    }
}
