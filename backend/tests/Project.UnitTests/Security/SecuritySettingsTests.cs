using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Builder;
using Project.Api.Security;
using Xunit;

namespace Project.UnitTests.Security;

public class SecuritySettingsTests
{
    private static bool IsValid(object settings) =>
        Validator.TryValidateObject(settings, new ValidationContext(settings), [], validateAllProperties: true);

    private static bool SessionRulesPass(SessionSettings settings) =>
        new SessionSettingsValidator().Validate(null, settings).Succeeded;

    [Fact]
    public void Defaults_MatchTheApprovedValues()
    {
        Assert.Equal(5, new LockoutSettings().MaxFailedAttempts);
        Assert.Equal(15, new LockoutSettings().Minutes);
        Assert.Equal(120, new RateLimitSettings().LoginPerMinute);
        Assert.Equal(60, new RateLimitSettings().JoinClassPerMinute);
        Assert.Equal(60, new RateLimitSettings().RegisterPerMinute);
        Assert.Equal(2, new SessionSettings().AbsoluteHours);
        Assert.Equal(15, new SessionSettings().InactivityMinutes);
        Assert.Equal(5, new SessionSettings().SecurityStampMinutes);
        Assert.Empty(new ForwardedProxySettings().KnownProxies);
        Assert.Empty(new ForwardedProxySettings().KnownNetworks);
        Assert.Equal(string.Empty, new DataProtectionSettings().KeysPath);
    }

    [Fact]
    public void Defaults_AreValid()
    {
        Assert.True(IsValid(new LockoutSettings()));
        Assert.True(IsValid(new RateLimitSettings()));
        Assert.True(IsValid(new SessionSettings()));
        Assert.True(SessionRulesPass(new SessionSettings()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    public void LockoutSettings_WhenAttemptsAreOutOfRange_AreInvalid(int attempts) =>
        Assert.False(IsValid(new LockoutSettings { MaxFailedAttempts = attempts }));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1441)]
    public void LockoutSettings_WhenMinutesAreOutOfRange_AreInvalid(int minutes) =>
        Assert.False(IsValid(new LockoutSettings { Minutes = minutes }));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(10001)]
    public void RateLimitSettings_WhenALimitIsOutOfRange_AreInvalid(int limit)
    {
        Assert.False(IsValid(new RateLimitSettings { LoginPerMinute = limit }));
        Assert.False(IsValid(new RateLimitSettings { JoinClassPerMinute = limit }));
        Assert.False(IsValid(new RateLimitSettings { RegisterPerMinute = limit }));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(25)]
    public void SessionSettings_WhenAbsoluteHoursAreOutOfRange_AreInvalid(int hours) =>
        Assert.False(IsValid(new SessionSettings { AbsoluteHours = hours }));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1441)]
    public void SessionSettings_WhenInactivityIsOutOfRange_AreInvalid(int minutes) =>
        Assert.False(IsValid(new SessionSettings { InactivityMinutes = minutes }));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(61)]
    public void SessionSettings_WhenSecurityStampIsOutOfRange_AreInvalid(int minutes) =>
        Assert.False(IsValid(new SessionSettings { SecurityStampMinutes = minutes }));

    [Fact]
    public void SessionValidator_WhenInactivityIsLongerThanAbsoluteTime_Fails()
    {
        var settings = new SessionSettings { AbsoluteHours = 1, InactivityMinutes = 61, SecurityStampMinutes = 5 };

        var result = new SessionSettingsValidator().Validate(null, settings);

        Assert.True(result.Failed);
        Assert.Contains("Session:InactivityMinutes", result.FailureMessage);
    }

    [Fact]
    public void SessionValidator_WhenInactivityEqualsAbsoluteTime_Passes()
    {
        var settings = new SessionSettings { AbsoluteHours = 1, InactivityMinutes = 60, SecurityStampMinutes = 5 };

        Assert.True(SessionRulesPass(settings));
    }

    [Theory]
    [InlineData(8, false)]
    [InlineData(15, false)]
    [InlineData(7, true)]
    public void SessionValidator_ChecksTheSecurityStampAgainstHalfOfInactivity(int stampMinutes, bool expected)
    {
        var settings = new SessionSettings { InactivityMinutes = 15, SecurityStampMinutes = stampMinutes };

        var result = new SessionSettingsValidator().Validate(null, settings);

        Assert.Equal(expected, result.Succeeded);
        if (!expected)
        {
            Assert.Contains("Session:SecurityStampMinutes", result.FailureMessage);
        }
    }

    [Fact]
    public void ConfigureProxies_WithValidEntries_TrustsThem()
    {
        var settings = new ForwardedProxySettings { KnownProxies = ["10.0.0.5"], KnownNetworks = ["172.18.0.0/16"] };
        var options = new ForwardedHeadersOptions();

        ForwardedHeadersExtensions.ConfigureProxies(options, settings);

        Assert.Contains(System.Net.IPAddress.Parse("10.0.0.5"), options.KnownProxies);
        Assert.Single(options.KnownIPNetworks);
    }

    [Theory]
    [InlineData("not-an-address")]
    [InlineData("")]
    [InlineData("10.0.0.0/8")]
    public void ConfigureProxies_WhenAProxyEntryIsNotAnAddress_ThrowsAndNamesTheSetting(string entry)
    {
        var settings = new ForwardedProxySettings { KnownProxies = [entry] };

        var exception = Assert.Throws<InvalidOperationException>(
            () => ForwardedHeadersExtensions.ConfigureProxies(new ForwardedHeadersOptions(), settings));

        Assert.Contains("ForwardedHeaders:KnownProxies", exception.Message);
    }

    [Theory]
    [InlineData("10.0.0.1")]
    [InlineData("10.0.0.0/33")]
    [InlineData("not-a-network/8")]
    public void ConfigureProxies_WhenANetworkEntryIsUnreadable_ThrowsAndNamesTheSetting(string entry)
    {
        var settings = new ForwardedProxySettings { KnownNetworks = [entry] };

        var exception = Assert.Throws<InvalidOperationException>(
            () => ForwardedHeadersExtensions.ConfigureProxies(new ForwardedHeadersOptions(), settings));

        Assert.Contains("ForwardedHeaders:KnownNetworks", exception.Message);
    }
}
