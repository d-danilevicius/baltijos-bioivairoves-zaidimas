using System.Collections.Generic;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace Project.IntegrationTests.Security;

// The source address of a request is set by the header of RequestLimitApiFixture.
// HTTPS_PORT makes the HTTPS redirection active in the tests.
public class TrustedProxyApiFixture : RequestLimitApiFixture
{
    public const string ProxyAddress = "10.30.0.1";
    public const string UnlistedAddress = "10.30.0.9";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ForwardedHeaders:KnownProxies:0"] = ProxyAddress,
            ["HTTPS_PORT"] = "443"
        }));
    }
}

public class NoProxyApiFixture : RequestLimitApiFixture
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["HTTPS_PORT"] = "443"
        }));
    }
}
