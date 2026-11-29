using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Project.Api.DTOs.Requests;
using Project.Api.DTOs.Responses;
using Project.Api.Entities;
using Project.Api.Security;

namespace Project.Api.Services;

public class LoginService : ILoginService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly System.TimeProvider _timeProvider;
    private readonly ILogger<LoginService> _logger;
    private readonly IActionLogWriter _actionLogWriter;

    public LoginService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        System.TimeProvider timeProvider,
        ILogger<LoginService> logger,
        IActionLogWriter actionLogWriter)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _timeProvider = timeProvider;
        _logger = logger;
        _actionLogWriter = actionLogWriter;
    }

    public async Task<LoginResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));

        var email = request.Email;
        var password = request.Password;

        var user = await _userManager.FindByEmailAsync(email);

        var occurred = _timeProvider.GetUtcNow().UtcDateTime;

        if (user == null)
        {
            await _actionLogWriter.WriteAsync(null, ActionName.Login.Failed, occurred, cancellationToken);
            _logger.LogInformation("Login failed for unknown account");
            return LoginResult.InvalidCredentials();
        }

        // FR-001: five wrong passwords lock the account (Identity lockout); the answer stays the same as for a wrong password
        var check = await _signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (check.IsLockedOut)
        {
            await _actionLogWriter.WriteAsync(user.Id, ActionName.Login.LockedOut, occurred, cancellationToken);
            _logger.LogInformation("Login rejected for locked out user {UserId}", user.Id);
            return LoginResult.InvalidCredentials();
        }

        if (!check.Succeeded)
        {
            await _actionLogWriter.WriteAsync(user.Id, ActionName.Login.Failed, occurred, cancellationToken);
            _logger.LogInformation("Login failed for user {UserId}", user.Id);
            return LoginResult.InvalidCredentials();
        }

        // password correct
        if (user.IsBlocked)
        {
            await _actionLogWriter.WriteAsync(user.Id, ActionName.Login.Failed, occurred, cancellationToken);
            _logger.LogInformation("Login attempt for blocked user {UserId}", user.Id);
            return LoginResult.Blocked();
        }

        // NFR-023: the audit entry is written before the cookie is issued, so a login is never granted without a record.
        await _actionLogWriter.WriteAsync(user.Id, ActionName.Login.Success, occurred, cancellationToken);
        await _signInManager.SignInAsync(user, SessionStartProperty.Create(_timeProvider.GetUtcNow()));

        var roles = await _userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? string.Empty;

        var resp = new LoggedInUserResponse
        {
            Id = user.Id,
            UserName = user.UserName ?? string.Empty,
            Role = role
        };

        _logger.LogInformation("Login succeeded for user {UserId}", user.Id);
        return LoginResult.Succeeded(resp);
    }

    public async Task LogoutAsync(string userId, CancellationToken cancellationToken)
    {
        await UpdateSecurityStampAsync(userId);
        await _signInManager.SignOutAsync();
        var occurred = _timeProvider.GetUtcNow().UtcDateTime;
        await _actionLogWriter.WriteAsync(userId, ActionName.Logout, occurred, cancellationToken);
        _logger.LogInformation("Logout for user {UserId}", userId ?? "<null>");
    }

    // FR-010: a new security stamp ends the other copies of the cookie at their next check.
    // A failure is logged without secrets; the browser is still signed out. A cancellation is not swallowed.
    private async Task UpdateSecurityStampAsync(string userId)
    {
        if (string.IsNullOrEmpty(userId))
        {
            return;
        }

        try
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return;
            }

            var result = await _userManager.UpdateSecurityStampAsync(user);
            if (!result.Succeeded)
            {
                var codes = string.Join(",", result.Errors.Select(error => error.Code));
                _logger.LogWarning("Security stamp update failed for user {UserId}: {ErrorCodes}", userId, codes);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogWarning("Security stamp update failed for user {UserId}: {ExceptionType}", userId, exception.GetType().Name);
        }
    }
}
