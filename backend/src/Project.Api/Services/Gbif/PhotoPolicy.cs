using Microsoft.Extensions.Options;
using Project.Api.Integrations.Gbif;

namespace Project.Api.Services;

// VT-032: a photo is kept only when its host is allowed, it is served over https and its licence allows the use
public class PhotoPolicy
{
    private static readonly (string Path, string Text)[] Licences =
    [
        ("/licenses/by-nc/", "CC BY-NC"),
        ("/licenses/by/", "CC BY"),
        ("/publicdomain/zero/", "CC0")
    ];

    private readonly string[] _hosts;

    public PhotoPolicy(IOptions<GbifOptions> options)
    {
        _hosts = options.Value.PhotoHosts;
    }

    // The first photo that satisfies all rules; a rejected photo does not hide a later valid one
    public GbifPhoto? ApproveFirst(IReadOnlyList<GbifPhoto>? photos) =>
        photos?.Select(Approve).OfType<GbifPhoto>().FirstOrDefault();

    public GbifPhoto? Approve(GbifPhoto? photo)
    {
        if (photo is null || !IsAllowedAddress(photo.Url))
        {
            return null;
        }

        var licence = ShortLicence(photo.License);
        if (licence is null)
        {
            return null;
        }

        // The help shows the licence and the link to the photo page together
        var sourceUrl = SecureOrNull(photo.SourceUrl);
        return sourceUrl is null ? null : photo with { License = licence, SourceUrl = sourceUrl };
    }

    private bool IsAllowedAddress(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && _hosts.Contains(uri.Host, StringComparer.OrdinalIgnoreCase);

    private static string? SecureOrNull(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps ? url : null;

    // "http://creativecommons.org/licenses/by-nc/4.0/" becomes "CC BY-NC 4.0"
    private static string? ShortLicence(string? licence)
    {
        if (!Uri.TryCreate(licence, UriKind.Absolute, out var uri) || uri.Host != "creativecommons.org")
        {
            return null;
        }

        foreach (var (path, text) in Licences)
        {
            if (uri.AbsolutePath.StartsWith(path, StringComparison.Ordinal))
            {
                var version = uri.AbsolutePath[path.Length..].Split('/')[0];
                return version.Length > 0 ? $"{text} {version}" : null;
            }
        }

        return null;
    }
}
