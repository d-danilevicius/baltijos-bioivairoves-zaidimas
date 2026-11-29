using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Project.Api.Data;
using Project.Api.Entities;
using Xunit;

namespace Project.IntegrationTests.Login;

public class LoginLockoutEndpointTests : IClassFixture<LoginApiFixture>
{
    private const string Password = "StrongPass123";
    private const string WrongPassword = "WrongPass!1";

    private readonly LoginApiFixture _fixture;
    private readonly LoginTestHelper _helper;

    public LoginLockoutEndpointTests(LoginApiFixture fixture)
    {
        _fixture = fixture;
        var client = fixture.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
        _helper = new LoginTestHelper(fixture, client);
    }

    [Fact]
    public async Task Login_ForWrongPasswordUnknownEmailAndLockedAccount_ReturnsTheSame401Body()
    {
        var email = await CreateLockedUserAsync();
        var existing = NewUser();
        await _helper.CreateUserAsync(existing.Email, existing.UserName, Password);
        var wrongPassword = await _helper.LoginAsync(existing.Email, WrongPassword);
        var unknownEmail = await _helper.LoginAsync("nobody" + Guid.NewGuid().ToString("N")[..8] + "@example.com", WrongPassword);
        var locked = await _helper.LoginAsync(email, Password);

        var bodies = new[] { wrongPassword, unknownEmail, locked };
        foreach (var response in bodies)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        var shapes = await Task.WhenAll(bodies.Select(ReadShapeAsync));
        Assert.Single(shapes.Distinct());
        Assert.Contains("InvalidCredentials", shapes[0]);
    }

    [Fact]
    public async Task Login_WhenTheAccountIsLocked_WritesLockedOutAndNoEmailOrPasswordToTheLogs()
    {
        var email = await CreateLockedUserAsync();

        await _helper.LoginAsync(email, Password);

        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var user = await db.Users.SingleAsync(u => u.Email == email);
        var actions = await db.ActionLogs.Where(a => a.UserId == user.Id).Select(a => a.Action).ToListAsync();
        Assert.Contains(ActionName.Login.LockedOut, actions);
        Assert.DoesNotContain(actions, action => action.Contains(email) || action.Contains(Password));
        string[] serverLogs;
        lock (_fixture.Logs)
        {
            serverLogs = _fixture.Logs.ToArray();
        }

        Assert.DoesNotContain(serverLogs, line => line.Contains(email) || line.Contains(Password) || line.Contains(WrongPassword));
    }

    [Fact]
    public async Task Login_AfterFiveWrongPasswords_LocksForFifteenMinutes()
    {
        var email = await CreateLockedUserAsync();

        using var scope = _fixture.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync(email);
        var remaining = user!.LockoutEnd!.Value - DateTimeOffset.UtcNow;
        Assert.InRange(remaining, TimeSpan.FromMinutes(14), TimeSpan.FromMinutes(15));
    }

    [Fact]
    public async Task Login_WhenTheLockoutHasEnded_AcceptsTheCorrectPassword()
    {
        var email = await CreateLockedUserAsync();
        using (var scope = _fixture.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByEmailAsync(email);
            await userManager.SetLockoutEndDateAsync(user!, DateTimeOffset.UtcNow.AddSeconds(-1));
        }

        var response = await _helper.LoginAsync(email, Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Login_ForABlockedAccount_Returns403AndDoesNotWriteAccessDenied()
    {
        var user = NewUser();
        var userId = await _helper.CreateUserAsync(user.Email, user.UserName, Password, isBlocked: true);

        var response = await _helper.LoginAsync(user.Email, Password);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var actions = await db.ActionLogs.Where(a => a.UserId == userId).Select(a => a.Action).ToListAsync();
        Assert.DoesNotContain(ActionName.Access.Denied, actions);
    }

    private static (string Email, string UserName) NewUser() =>
        (LoginTestHelper.Unique("e") + "@example.com", LoginTestHelper.Unique("u"));

    private async Task<string> CreateLockedUserAsync()
    {
        var user = NewUser();
        await _helper.CreateUserAsync(user.Email, user.UserName, Password);
        for (var i = 0; i < 5; i++)
        {
            await _helper.LoginAsync(user.Email, WrongPassword);
        }

        return user.Email;
    }

    private static async Task<string> ReadShapeAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;
        var codes = root.GetProperty("errors").GetProperty("").EnumerateArray().Select(e => e.GetString());
        return $"{root.GetProperty("status").GetInt32()}|{root.GetProperty("title").GetString()}|{string.Join(",", codes)}";
    }
}
