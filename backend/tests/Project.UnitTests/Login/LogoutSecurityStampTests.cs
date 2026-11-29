using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Project.Api.Data;
using Project.Api.DTOs.Requests;
using Project.Api.Entities;
using Project.Api.Security;
using Project.Api.Services;
using Xunit;

namespace Project.UnitTests.Login;

public class LogoutSecurityStampTests
{
    private const string Email = "stamp@example.com";
    private const string Password = "CorrectPassword1!";

    [Fact]
    public async Task LoginAsync_WithValidCredentials_SignsInWithTheSessionStartTime()
    {
        using var test = await StampTest.CreateAsync(StampMode.Normal);

        await test.LoginService.LoginAsync(new LoginRequest { Email = Email, Password = Password }, CancellationToken.None);

        var stored = test.SignInManager.SignInProperties.Single().Items[SessionStartProperty.StartedAtUtcKey];
        var started = DateTimeOffset.Parse(stored!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        Assert.Equal(test.Time.GetUtcNow(), started);
    }

    [Fact]
    public async Task LogoutAsync_UpdatesTheSecurityStampBeforeSigningOut()
    {
        using var test = await StampTest.CreateAsync(StampMode.Normal);
        var before = (await test.UserManager.FindByIdAsync(test.UserId))!.SecurityStamp;

        await test.LoginService.LogoutAsync(test.UserId, CancellationToken.None);

        var after = (await test.UserManager.FindByIdAsync(test.UserId))!.SecurityStamp;
        Assert.NotEqual(before, after);
        Assert.Equal(["UpdateSecurityStamp", "SignOut"], test.Events);
    }

    [Fact]
    public async Task LogoutAsync_WhenTheStampUpdateReturnsAFailedResult_StillSignsOutAndLogsTheFailure()
    {
        using var test = await StampTest.CreateAsync(StampMode.Failed);

        await test.LoginService.LogoutAsync(test.UserId, CancellationToken.None);

        Assert.Contains("SignOut", test.Events);
        Assert.Contains(test.Logs, line => line.Contains(test.UserId) && line.Contains("StampUpdateFailed"));
        Assert.Contains(ActionName.Logout, await test.ActionsAsync());
    }

    [Fact]
    public async Task LogoutAsync_WhenTheStampUpdateThrows_StillSignsOutAndLogsTheFailure()
    {
        using var test = await StampTest.CreateAsync(StampMode.Throws);

        await test.LoginService.LogoutAsync(test.UserId, CancellationToken.None);

        Assert.Contains("SignOut", test.Events);
        Assert.Contains(test.Logs, line => line.Contains(test.UserId));
        Assert.Contains(ActionName.Logout, await test.ActionsAsync());
    }

    [Fact]
    public async Task LogoutAsync_WhenTheFailureIsLogged_DoesNotLogTheSecurityStamp()
    {
        using var test = await StampTest.CreateAsync(StampMode.Failed);
        var stamp = (await test.UserManager.FindByIdAsync(test.UserId))!.SecurityStamp!;

        await test.LoginService.LogoutAsync(test.UserId, CancellationToken.None);

        Assert.DoesNotContain(test.Logs, line => line.Contains(stamp));
    }

    [Fact]
    public async Task LogoutAsync_WhenTheStampUpdateIsCancelled_DoesNotSwallowTheCancellation()
    {
        using var test = await StampTest.CreateAsync(StampMode.Cancelled);

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => test.LoginService.LogoutAsync(test.UserId, CancellationToken.None));
    }

    private enum StampMode { Normal, Failed, Throws, Cancelled }

    private sealed class StampTest : IDisposable
    {
        private readonly Registration.TestServiceFactory _factory;
        private readonly IServiceScope _scope;

        private StampTest(Registration.TestServiceFactory factory, IServiceScope scope)
        {
            _factory = factory;
            _scope = scope;
        }

        public TestTimeProvider Time { get; } = new();
        public List<string> Events { get; } = new();
        public string UserId { get; private set; } = string.Empty;
        public LoginService LoginService { get; private set; } = null!;
        public RecordingSignInManager SignInManager { get; private set; } = null!;
        public UserManager<ApplicationUser> UserManager { get; private set; } = null!;
        public List<string> Logs => _factory.Logs;

        public static async Task<StampTest> CreateAsync(StampMode mode)
        {
            var factory = await Registration.TestServiceFactory.CreateAsync();
            var test = new StampTest(factory, factory.ServiceProvider.CreateScope());
            await test.SetUpAsync(mode);
            return test;
        }

        public async Task<string[]> ActionsAsync()
        {
            var db = _scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            return await db.ActionLogs.Select(log => log.Action).ToArrayAsync();
        }

        public void Dispose()
        {
            _scope.Dispose();
            _factory.Dispose();
        }

        private async Task SetUpAsync(StampMode mode)
        {
            var provider = _scope.ServiceProvider;
            UserManager = ActivatorUtilities.CreateInstance<StampUserManager>(provider, mode, Events);
            var user = new ApplicationUser { UserName = "stamp_user", Email = Email };
            await UserManager.CreateAsync(user, Password);
            await UserManager.AddToRoleAsync(user, RoleName.Student);
            UserId = user.Id;

            SignInManager = ActivatorUtilities.CreateInstance<RecordingSignInManager>(provider, UserManager, Events);
            LoginService = new LoginService(
                UserManager,
                SignInManager,
                Time,
                provider.GetRequiredService<ILogger<LoginService>>(),
                provider.GetRequiredService<IActionLogWriter>());
        }
    }

    private sealed class StampUserManager : UserManager<ApplicationUser>
    {
        private readonly StampMode _mode;
        private readonly List<string> _events;

        public StampUserManager(
            StampMode mode,
            List<string> events,
            IUserStore<ApplicationUser> store,
            IOptions<IdentityOptions> optionsAccessor,
            IPasswordHasher<ApplicationUser> passwordHasher,
            IEnumerable<IUserValidator<ApplicationUser>> userValidators,
            IEnumerable<IPasswordValidator<ApplicationUser>> passwordValidators,
            ILookupNormalizer keyNormalizer,
            IdentityErrorDescriber errors,
            IServiceProvider services,
            ILogger<UserManager<ApplicationUser>> logger)
            : base(store, optionsAccessor, passwordHasher, userValidators, passwordValidators, keyNormalizer, errors, services, logger)
        {
            _mode = mode;
            _events = events;
        }

        public override Task<IdentityResult> UpdateSecurityStampAsync(ApplicationUser user)
        {
            _events.Add("UpdateSecurityStamp");
            return _mode switch
            {
                StampMode.Failed => Task.FromResult(IdentityResult.Failed(new IdentityError { Code = "StampUpdateFailed" })),
                StampMode.Throws => throw new InvalidOperationException("Stamp update failed"),
                StampMode.Cancelled => throw new OperationCanceledException(),
                _ => base.UpdateSecurityStampAsync(user)
            };
        }
    }

    private sealed class RecordingSignInManager : SignInManager<ApplicationUser>
    {
        private readonly List<string> _events;

        public RecordingSignInManager(
            UserManager<ApplicationUser> userManager,
            List<string> events,
            IHttpContextAccessor contextAccessor,
            IUserClaimsPrincipalFactory<ApplicationUser> claimsFactory,
            IOptions<IdentityOptions> optionsAccessor,
            ILogger<SignInManager<ApplicationUser>> logger,
            IAuthenticationSchemeProvider schemes,
            IUserConfirmation<ApplicationUser> confirmation)
            : base(userManager, contextAccessor, claimsFactory, optionsAccessor, logger, schemes, confirmation)
        {
            _events = events;
        }

        public List<AuthenticationProperties> SignInProperties { get; } = new();

        public override Task SignInAsync(ApplicationUser user, AuthenticationProperties authenticationProperties, string? authenticationMethod = null)
        {
            SignInProperties.Add(authenticationProperties);
            _events.Add("SignIn");
            return Task.CompletedTask;
        }

        public override Task SignOutAsync()
        {
            _events.Add("SignOut");
            return Task.CompletedTask;
        }
    }
}
