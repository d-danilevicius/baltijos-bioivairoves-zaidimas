using System.Net;
using IPNetwork = System.Net.IPNetwork;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;

namespace Project.Api.Security;

public static class ForwardedHeadersExtensions
{
    // FR-002: X-Forwarded-For and X-Forwarded-Proto are trusted only from the listed proxies and networks
    public static IServiceCollection AddProxyHeaders(this IServiceCollection services)
    {
        services.AddOptions<ForwardedHeadersOptions>().Configure<IOptions<ForwardedProxySettings>>(
            (options, settings) => ConfigureProxies(options, settings.Value));
        return services;
    }

    // With both lists empty nothing is trusted, so the middleware is not added at all
    public static IApplicationBuilder UseProxyHeaders(this WebApplication app)
    {
        var settings = app.Services.GetRequiredService<IOptions<ForwardedProxySettings>>().Value;
        return settings.KnownProxies.Length == 0 && settings.KnownNetworks.Length == 0
            ? app
            : app.UseForwardedHeaders();
    }

    public static void ConfigureProxies(ForwardedHeadersOptions options, ForwardedProxySettings settings)
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();

        foreach (var entry in settings.KnownProxies)
        {
            if (!IPAddress.TryParse(entry, out var address))
            {
                throw new InvalidOperationException($"{ForwardedProxySettings.SectionName}:{nameof(ForwardedProxySettings.KnownProxies)} contains an entry that is not an IP address.");
            }

            options.KnownProxies.Add(address);
        }

        foreach (var entry in settings.KnownNetworks)
        {
            if (!IPNetwork.TryParse(entry, out var network))
            {
                throw new InvalidOperationException($"{ForwardedProxySettings.SectionName}:{nameof(ForwardedProxySettings.KnownNetworks)} contains an entry that is not an address with a prefix length.");
            }

            options.KnownIPNetworks.Add(network);
        }
    }
}
