using System.Collections.Generic;
using System.Net;
using System.Threading;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Project.IntegrationTests.Registration;

namespace Project.IntegrationTests.Security;

// Low limits (login 5, class join 3, registration 4) and a test client address taken from a header,
// so that every test has its own counters.
public class RequestLimitApiFixture : RegistrationApiFixture
{
    public const string ClientAddressHeader = "X-Test-Client-Address";
    public const int LoginLimit = 5;
    public const int JoinLimit = 3;
    public const int RegisterLimit = 4;

    private int _nextAddress;

    public string NewClientAddress() => "10.20.0." + (Interlocked.Increment(ref _nextAddress) % 250 + 1);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["RateLimits:LoginPerMinute"] = LoginLimit.ToString(),
            ["RateLimits:JoinClassPerMinute"] = JoinLimit.ToString(),
            ["RateLimits:RegisterPerMinute"] = RegisterLimit.ToString()
        }));

        builder.ConfigureServices(services => services.AddTransient<Microsoft.AspNetCore.Hosting.IStartupFilter, ClientAddressStartupFilter>());
    }

    private sealed class ClientAddressStartupFilter : IStartupFilter
    {
        public System.Action<IApplicationBuilder> Configure(System.Action<IApplicationBuilder> next) => app =>
        {
            app.Use(async (context, nextMiddleware) =>
            {
                if (context.Request.Headers.TryGetValue(ClientAddressHeader, out var value) && IPAddress.TryParse(value, out var address))
                {
                    context.Connection.RemoteIpAddress = address;
                }

                await nextMiddleware();
            });
            next(app);
        };
    }
}
