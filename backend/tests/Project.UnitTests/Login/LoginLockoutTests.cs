using System;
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
using Project.Api.Services;
using Xunit;

namespace Project.UnitTests.Login;

public class LoginLockoutTests
{
    private const string Email = "lockout@example.com";
    private const string Password = "CorrectPassword1!";
    private const string WrongPassword = "WrongPassword1!";

    [Fact]
    public async Task LoginAsync_AfterFiveWrongPasswords_LocksTheAccount()
    {
        using var test = await LockoutTest.CreateAsync();

        await test.LoginManyAsync(Email, WrongPassword, 5);

        var user = await test.UserManager.FindByEmailAsync(Email);
        Assert.True(await test.UserManager.IsLockedOutAsync(user!));
    }

    [Fact]
    public async Task LoginAsync_AfterFourWrongPasswords_DoesNotLockTheAccount()
    {
        using var test = await LockoutTest.CreateAsync();

        await test.LoginManyAsync(Email, WrongPassword, 4);

        var user = await test.UserManager.FindByEmailAsync(Email);
        Assert.False(await test.UserManager.IsLockedOutAsync(user!));
    }

    [Fact]
    public async Task LoginAsync_WhenLockedWithCorrectPassword_ReturnsInvalidCredentials()
    {
        using var test = await LockoutTest.CreateAsync();
        await test.LoginManyAsync(Email, WrongPassword, 5);

        var result = await test.LoginAsync(Email, Password);

        Assert.Equal(LoginOutcome.InvalidCredentials, result.Outcome);
    }

    [Fact]
    public async Task LoginAsync_WhenLockedWithCorrectPassword_WritesLockedOutAndNoSuccess()
    {
        using var test = await LockoutTest.CreateAsync();
        await test.LoginManyAsync(Email, WrongPassword, 5);

        await test.LoginAsync(Email, Password);

        var actions = await test.ActionsAsync();
        Assert.Contains(ActionName.Login.LockedOut, actions);
        Assert.DoesNotContain(ActionName.Login.Success, actions);
        Assert.Empty(test.SignIns);
    }

    [Fact]
    public async Task LoginAsync_WhenLocked_DoesNotRevealItInTheLogs()
    {
        using var test = await LockoutTest.CreateAsync();
        await test.LoginManyAsync(Email, WrongPassword, 5);

        await test.LoginAsync(Email, Password);

        Assert.DoesNotContain(test.Logs, line => line.Contains(Email, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task LoginAsync_WithUnknownEmailAndWithWrongPassword_ReturnSameResult()
    {
        using var test = await LockoutTest.CreateAsync();

        var unknown = await test.LoginAsync("nobody@example.com", WrongPassword);
        var wrong = await test.LoginAsync(Email, WrongPassword);

        Assert.Equal(LoginOutcome.InvalidCredentials, unknown.Outcome);
        Assert.Equal(unknown.Outcome, wrong.Outcome);
        Assert.Equal(unknown.Response, wrong.Response);
    }

    [Fact]
    public async Task LoginAsync_AfterSuccessfulLogin_ResetsTheFailedCounter()
    {
        using var test = await LockoutTest.CreateAsync();
        await test.LoginManyAsync(Email, WrongPassword, 4);

        var success = await test.LoginAsync(Email, Password);
        await test.LoginManyAsync(Email, WrongPassword, 4);
        var again = await test.LoginAsync(Email, Password);

        Assert.Equal(LoginOutcome.Succeeded, success.Outcome);
        Assert.Equal(LoginOutcome.Succeeded, again.Outcome);
    }

    [Fact]
    public async Task LoginAsync_WhenBlockedAndNotLockedWithCorrectPassword_ReturnsBlocked()
    {
        using var test = await LockoutTest.CreateAsync(isBlocked: true);

        var result = await test.LoginAsync(Email, Password);

        Assert.Equal(LoginOutcome.Blocked, result.Outcome);
    }

    private sealed class LockoutTest : IDisposable
    {
        private readonly Registration.TestServiceFactory _factory;
        private readonly IServiceScope _scope;
        private readonly LoginService _loginService;

        private LockoutTest(Registration.TestServiceFactory factory, IServiceScope scope, LoginService loginService, RecordingSignInManager signInManager)
        {
            _factory = factory;
            _scope = scope;
            _loginService = loginService;
            SignIns = signInManager.SignIns;
        }

        public UserManager<ApplicationUser> UserManager => _scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        public System.Collections.Generic.List<ApplicationUser> SignIns { get; }

        public System.Collections.Generic.List<string> Logs => _factory.Logs;

        public static async Task<LockoutTest> CreateAsync(bool isBlocked = false)
        {
            var factory = await Registration.TestServiceFactory.CreateAsync();
            var scope = factory.ServiceProvider.CreateScope();
            var provider = scope.ServiceProvider;
            var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = new ApplicationUser { UserName = "lockout_user", Email = Email, IsBlocked = isBlocked };
            await userManager.CreateAsync(user, Password);
            await userManager.AddToRoleAsync(user, RoleName.Student);

            var signInManager = ActivatorUtilities.CreateInstance<RecordingSignInManager>(provider);
            var loginService = new LoginService(
                userManager,
                signInManager,
                TimeProvider.System,
                provider.GetRequiredService<ILogger<LoginService>>(),
                provider.GetRequiredService<IActionLogWriter>());
            return new LockoutTest(factory, scope, loginService, signInManager);
        }

        public Task<LoginResult> LoginAsync(string email, string password) =>
            _loginService.LoginAsync(new LoginRequest { Email = email, Password = password }, CancellationToken.None);

        public async Task LoginManyAsync(string email, string password, int count)
        {
            for (var i = 0; i < count; i++)
            {
                await LoginAsync(email, password);
            }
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
    }

    private sealed class RecordingSignInManager : SignInManager<ApplicationUser>
    {
        public RecordingSignInManager(
            UserManager<ApplicationUser> userManager,
            IHttpContextAccessor contextAccessor,
            IUserClaimsPrincipalFactory<ApplicationUser> claimsFactory,
            IOptions<IdentityOptions> optionsAccessor,
            ILogger<SignInManager<ApplicationUser>> logger,
            IAuthenticationSchemeProvider schemes,
            IUserConfirmation<ApplicationUser> confirmation)
            : base(userManager, contextAccessor, claimsFactory, optionsAccessor, logger, schemes, confirmation)
        {
        }

        public System.Collections.Generic.List<ApplicationUser> SignIns { get; } = new();

        public override Task SignInAsync(ApplicationUser user, AuthenticationProperties authenticationProperties, string? authenticationMethod = null)
        {
            SignIns.Add(user);
            return Task.CompletedTask;
        }
    }
}
