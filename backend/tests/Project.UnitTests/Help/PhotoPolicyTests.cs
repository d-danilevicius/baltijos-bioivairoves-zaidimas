using Microsoft.Extensions.Options;
using Project.Api.Integrations.Gbif;
using Project.Api.Services;
using Xunit;

namespace Project.UnitTests.Help;

public class PhotoPolicyTests
{
    private const string Host = "photos.example.org";
    private const string ByNc = "http://creativecommons.org/licenses/by-nc/4.0/";
    private const string Source = "https://example.org/photo/1";

    private readonly PhotoPolicy _policy = new(Options.Create(new GbifOptions { PhotoHosts = [Host] }));

    [Fact]
    public void ApproveFirst_WhenTheFirstPhotoIsNotAllowed_ReturnsTheFirstAllowedPhoto()
    {
        var notAllowed = new GbifPhoto("http://" + Host + "/photos/1.jpg", ByNc, Source);
        var allowed = new GbifPhoto($"https://{Host}/photos/2.jpg", ByNc, Source);

        var approved = _policy.ApproveFirst([notAllowed, allowed]);

        Assert.Equal(allowed.Url, approved?.Url);
    }

    [Fact]
    public void ApproveFirst_WithoutPhotos_ReturnsNull()
    {
        Assert.Null(_policy.ApproveFirst(null));
        Assert.Null(_policy.ApproveFirst([new GbifPhoto("https://other.example.org/1.jpg", ByNc, Source)]));
    }

    [Theory]
    [InlineData("http://creativecommons.org/licenses/by-nc/4.0/", "CC BY-NC 4.0")]
    [InlineData("https://creativecommons.org/licenses/by-nc/4.0/legalcode", "CC BY-NC 4.0")]
    [InlineData("http://creativecommons.org/licenses/by/4.0/", "CC BY 4.0")]
    [InlineData("http://creativecommons.org/licenses/by/3.0/", "CC BY 3.0")]
    [InlineData("http://creativecommons.org/publicdomain/zero/1.0/", "CC0 1.0")]
    public void Approve_WithAnAllowedLicence_ReturnsThePhotoWithTheShortLicenceText(string licence, string expected)
    {
        var photo = new GbifPhoto($"https://{Host}/photos/1.jpg", licence, "https://example.org/photo/1");

        var approved = _policy.Approve(photo);

        Assert.NotNull(approved);
        Assert.Equal(expected, approved.License);
        Assert.Equal(photo.Url, approved.Url);
        Assert.Equal(photo.SourceUrl, approved.SourceUrl);
    }

    [Theory]
    [InlineData("http://creativecommons.org/licenses/by-nd/4.0/")]
    [InlineData("http://creativecommons.org/licenses/by-sa/4.0/")]
    [InlineData("http://creativecommons.org/licenses/by-nc-sa/4.0/")]
    [InlineData("http://creativecommons.org/licenses/by-nc-nd/4.0/")]
    [InlineData("All rights reserved")]
    [InlineData("")]
    [InlineData(null)]
    public void Approve_WithANotAllowedOrMissingLicence_ReturnsNull(string? licence)
    {
        var photo = new GbifPhoto($"https://{Host}/photos/1.jpg", licence, Source);

        Assert.Null(_policy.Approve(photo));
    }

    [Theory]
    [InlineData("http://photos.example.org/photos/1.jpg")]
    [InlineData("https://other.example.org/photos/1.jpg")]
    [InlineData("https://photos.example.org.evil.com/photos/1.jpg")]
    [InlineData("not an address")]
    [InlineData("")]
    public void Approve_WithANotAllowedAddress_ReturnsNull(string url)
    {
        var photo = new GbifPhoto(url, ByNc, Source);

        Assert.Null(_policy.Approve(photo));
    }

    [Fact]
    public void Approve_WithAHostInDifferentLetterCase_ReturnsThePhoto()
    {
        var photo = new GbifPhoto("https://PHOTOS.example.org/photos/1.jpg", ByNc, Source);

        Assert.NotNull(_policy.Approve(photo));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("http://example.org/photo/1")]
    [InlineData("")]
    [InlineData(null)]
    public void Approve_WithoutASecureSourceLink_ReturnsNull(string? sourceUrl)
    {
        var photo = new GbifPhoto($"https://{Host}/photos/1.jpg", ByNc, sourceUrl);

        Assert.Null(_policy.Approve(photo));
    }

    [Fact]
    public void ApproveFirst_WhenTheFirstPhotoHasNoSourceLink_ReturnsTheFirstPhotoWithALink()
    {
        var withoutLink = new GbifPhoto($"https://{Host}/photos/1.jpg", ByNc, null);
        var withLink = new GbifPhoto($"https://{Host}/photos/2.jpg", ByNc, Source);

        var approved = _policy.ApproveFirst([withoutLink, withLink]);

        Assert.Equal(withLink.Url, approved?.Url);
    }

    [Fact]
    public void Approve_WithNoPhoto_ReturnsNull()
    {
        Assert.Null(_policy.Approve(null));
    }

    [Fact]
    public void Approve_WhenNoHostIsConfigured_ReturnsNull()
    {
        var policy = new PhotoPolicy(Options.Create(new GbifOptions()));

        Assert.Null(policy.Approve(new GbifPhoto($"https://{Host}/photos/1.jpg", ByNc, Source)));
    }
}
