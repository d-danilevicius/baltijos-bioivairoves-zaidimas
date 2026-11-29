using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Project.IntegrationTests.Security;

public class ForwardedHeadersTests : IClassFixture<TrustedProxyApiFixture>, IClassFixture<NoProxyApiFixture>
{
    private readonly TrustedProxyApiFixture _trusted;
    private readonly NoProxyApiFixture _noProxy;

    public ForwardedHeadersTests(TrustedProxyApiFixture trusted, NoProxyApiFixture noProxy)
    {
        _trusted = trusted;
        _noProxy = noProxy;
    }

    private static HttpClient CreateClient(RequestLimitApiFixture fixture, string source, string scheme = "https")
    {
        var client = fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri(scheme + "://localhost")
        });
        client.DefaultRequestHeaders.Add(RequestLimitApiFixture.ClientAddressHeader, source);
        return client;
    }

    private static Task<HttpResponseMessage> Login(HttpClient client, string? forwardedFor)
    {
        var message = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new { email = "nobody@example.com", password = "WrongPass!1" })
        };
        if (forwardedFor is not null) message.Headers.Add("X-Forwarded-For", forwardedFor);
        return client.SendAsync(message);
    }

    private static Task<HttpResponseMessage> Health(HttpClient client, string? forwardedProto, string? forwardedHost = null)
    {
        var message = new HttpRequestMessage(HttpMethod.Get, "/api/health");
        if (forwardedProto is not null) message.Headers.Add("X-Forwarded-Proto", forwardedProto);
        if (forwardedHost is not null) message.Headers.Add("X-Forwarded-Host", forwardedHost);
        return client.SendAsync(message);
    }

    private static async Task FillLoginLimitAsync(HttpClient client, Func<int, string> forwardedFor)
    {
        for (var i = 0; i < RequestLimitApiFixture.LoginLimit; i++)
        {
            var response = await Login(client, forwardedFor(i));
            Assert.NotEqual(HttpStatusCode.TooManyRequests, response.StatusCode);
        }
    }

    private static bool IsHttpsRedirect(HttpResponseMessage response) =>
        (int)response.StatusCode is 307 or 308 && response.Headers.Location?.Scheme == "https";

    [Fact]
    public async Task TrustedProxy_CountsEachForwardedClientSeparately()
    {
        var client = CreateClient(_trusted, TrustedProxyApiFixture.ProxyAddress);
        await FillLoginLimitAsync(client, _ => "203.0.113.1");

        var sameClient = await Login(client, "203.0.113.1");
        var otherClient = await Login(client, "203.0.113.2");

        Assert.Equal(HttpStatusCode.TooManyRequests, sameClient.StatusCode);
        Assert.NotEqual(HttpStatusCode.TooManyRequests, otherClient.StatusCode);
    }

    [Fact]
    public async Task TrustedProxy_UsesForwardedProtoAndSkipsTheHttpsRedirection()
    {
        var client = CreateClient(_trusted, TrustedProxyApiFixture.ProxyAddress, "http");

        var response = await Health(client, "https");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task TrustedProxy_RedirectsHttpRequestsWithoutForwardedProtoAndIgnoresForwardedHost()
    {
        var client = CreateClient(_trusted, TrustedProxyApiFixture.ProxyAddress, "http");

        var response = await Health(client, forwardedProto: null, forwardedHost: "evil.example");

        Assert.True(IsHttpsRedirect(response));
        Assert.DoesNotContain("evil.example", response.Headers.Location!.Host);
    }

    [Fact]
    public async Task UnlistedSource_IgnoresForwardedForAndCountsTheRealAddress()
    {
        var client = CreateClient(_trusted, TrustedProxyApiFixture.UnlistedAddress);
        await FillLoginLimitAsync(client, i => "203.0.113." + (i + 10));

        var response = await Login(client, "203.0.113.99");

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [Fact]
    public async Task UnlistedSource_WithForgedForwardedProto_StillRedirectsToHttps()
    {
        var client = CreateClient(_trusted, TrustedProxyApiFixture.UnlistedAddress, "http");

        var response = await Health(client, "https");

        Assert.True(IsHttpsRedirect(response));
    }

    [Fact]
    public async Task EmptyProxyList_TrustsNoForwardedFor()
    {
        var client = CreateClient(_noProxy, TrustedProxyApiFixture.ProxyAddress);
        await FillLoginLimitAsync(client, i => "203.0.113." + (i + 10));

        var response = await Login(client, "203.0.113.99");

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [Fact]
    public async Task EmptyProxyList_TrustsNoForwardedProto()
    {
        var client = CreateClient(_noProxy, TrustedProxyApiFixture.ProxyAddress, "http");

        var response = await Health(client, "https");

        Assert.True(IsHttpsRedirect(response));
    }
}
