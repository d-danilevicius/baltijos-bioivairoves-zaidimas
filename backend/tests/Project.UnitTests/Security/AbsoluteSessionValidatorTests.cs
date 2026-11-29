using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Project.Api.Security;
using Xunit;

namespace Project.UnitTests.Security;

public class AbsoluteSessionValidatorTests
{
    private readonly TestTimeProvider _time = new();
    private readonly StubAuthenticationService _authentication = new();

    private AbsoluteSessionValidator CreateValidator(int absoluteHours = 2) =>
        new(Options.Create(new SessionSettings { AbsoluteHours = absoluteHours }), _time);

    private CookieValidatePrincipalContext CreateContext(string? startedAt)
    {
        var properties = new AuthenticationProperties();
        if (startedAt is not null)
        {
            properties.Items[SessionStartProperty.StartedAtUtcKey] = startedAt;
        }

        var httpContext = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection()
                .AddSingleton<IAuthenticationService>(_authentication)
                .BuildServiceProvider()
        };
        var scheme = new AuthenticationScheme(IdentityConstants.ApplicationScheme, null, typeof(CookieAuthenticationHandler));
        var principal = new ClaimsPrincipal(new ClaimsIdentity("test"));
        var ticket = new AuthenticationTicket(principal, properties, IdentityConstants.ApplicationScheme);
        return new CookieValidatePrincipalContext(httpContext, scheme, new CookieAuthenticationOptions(), ticket);
    }

    private string StartedAgo(TimeSpan age) =>
        _time.GetUtcNow().Subtract(age).ToString("O", CultureInfo.InvariantCulture);

    [Fact]
    public async Task ValidateAsync_WhenTheSessionIsOneSecondYoungerThanTwoHours_AcceptsIt()
    {
        var context = CreateContext(StartedAgo(new TimeSpan(1, 59, 59)));

        await CreateValidator().ValidateAsync(context);

        Assert.NotNull(context.Principal);
        Assert.Equal(0, _authentication.SignOutCount);
    }

    [Fact]
    public async Task ValidateAsync_WhenTheSessionIsExactlyTwoHoursOld_RejectsIt()
    {
        var context = CreateContext(StartedAgo(TimeSpan.FromHours(2)));

        await CreateValidator().ValidateAsync(context);

        Assert.Null(context.Principal);
    }

    [Fact]
    public async Task ValidateAsync_WhenTheSessionIsOlderThanTwoHours_RejectsItAndSignsOut()
    {
        var context = CreateContext(StartedAgo(TimeSpan.FromHours(3)));

        await CreateValidator().ValidateAsync(context);

        Assert.Null(context.Principal);
        Assert.Equal(1, _authentication.SignOutCount);
    }

    [Fact]
    public async Task ValidateAsync_WithoutAStartTime_RejectsTheSession()
    {
        var context = CreateContext(null);

        await CreateValidator().ValidateAsync(context);

        Assert.Null(context.Principal);
    }

    [Fact]
    public async Task ValidateAsync_WithAnUnreadableStartTime_RejectsTheSession()
    {
        var context = CreateContext("not-a-time");

        await CreateValidator().ValidateAsync(context);

        Assert.Null(context.Principal);
    }

    [Fact]
    public async Task ValidateAsync_WithAStartTimeInTheFuture_RejectsTheSession()
    {
        var context = CreateContext(StartedAgo(TimeSpan.FromMinutes(-5)));

        await CreateValidator().ValidateAsync(context);

        Assert.Null(context.Principal);
    }

    [Fact]
    public async Task ValidateAsync_UsesTheConfiguredAbsoluteHours()
    {
        var context = CreateContext(StartedAgo(TimeSpan.FromMinutes(61)));

        await CreateValidator(absoluteHours: 1).ValidateAsync(context);

        Assert.Null(context.Principal);
    }

    private sealed class StubAuthenticationService : IAuthenticationService
    {
        public int SignOutCount { get; private set; }

        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
        {
            SignOutCount++;
            return Task.CompletedTask;
        }

        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme) =>
            Task.FromResult(AuthenticateResult.NoResult());

        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) =>
            Task.CompletedTask;

        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) =>
            Task.CompletedTask;

        public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties) =>
            Task.CompletedTask;
    }
}
