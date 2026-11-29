using Microsoft.Extensions.Options;
using Project.Api.Integrations.Gbif;

namespace Project.Api.Services;

// VT-032: a photo is kept only when its host is allowed, it is served over https, its licence allows the use
// and the credit that the licence needs (a creator for CC BY and CC BY-NC) is present
public class PhotoPolicy
{
    private static readonly (string Path, string Text)[] Licences =
    [
        ("/licenses/by-nc/", "CC BY-NC"),
        ("/licenses/by/", "CC BY"),
        ("/publicdomain/zero/", "CC0")
    ];

    private const int MaxCreditLength = 200;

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
        var creator = TrimmedOrNull(photo.Creator);
        var rightsHolder = TrimmedOrNull(photo.RightsHolder);
        if (sourceUrl is null || IsTooLong(creator) || IsTooLong(rightsHolder) || !HasRequiredCredit(licence, creator))
        {
            return null;
        }

        return photo with { License = licence, SourceUrl = sourceUrl, Creator = creator, RightsHolder = rightsHolder };
    }

    // CC BY and CC BY-NC need the creator; the rights holder never replaces it. The same rule decides whether a stored photo is shown.
    public static bool HasRequiredCredit(string shortLicence, string? creator) =>
        !RequiresCredit(shortLicence) || !string.IsNullOrWhiteSpace(creator);

    public static bool RequiresCredit(string shortLicence) =>
        shortLicence.StartsWith("CC BY ", StringComparison.Ordinal) || shortLicence.StartsWith("CC BY-NC ", StringComparison.Ordinal);

    // "CC BY-NC 4.0" becomes "https://creativecommons.org/licenses/by-nc/4.0/"
    public static string? LicenceUrl(string shortLicence)
    {
        foreach (var (path, text) in Licences)
        {
            if (shortLicence.StartsWith(text + " ", StringComparison.Ordinal))
            {
                var version = shortLicence[(text.Length + 1)..];
                return $"https://creativecommons.org{path}{version}/";
            }
        }

        return null;
    }

    private static string? TrimmedOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsTooLong(string? value) => value is not null && value.Length > MaxCreditLength;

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
