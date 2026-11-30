using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Project.Api.DTOs.Requests;

namespace Project.Api.Services;

// Decides whether a registration may continue: the invitation code and the adult confirmation (feature 027), or open (feature 028)
public class RegistrationGate
{
    private readonly string _configuredCode;
    private readonly bool _isOpen;
    private readonly bool _isProduction;

    public RegistrationGate(IOptions<RegistrationOptions> options, IHostEnvironment environment)
    {
        _configuredCode = options.Value.InviteCode?.Trim() ?? string.Empty;
        _isOpen = options.Value.Open;
        _isProduction = environment.IsProduction();
    }

    // Returns the errors of the registration, or null when it may continue
    public Dictionary<string, string[]>? Check(RegisterRequest request)
    {
        if (_isOpen)
        {
            return null;
        }

        if (_configuredCode.Length == 0)
        {
            return _isProduction ? Error("inviteCode", "Closed") : null;
        }

        if (!CodeMatches(request.InviteCode))
        {
            return Error("inviteCode", "Invalid");
        }

        return request.AdultConfirmed ? null : Error("adultConfirmed", "Required");
    }

    private bool CodeMatches(string? requestCode)
    {
        var expected = Encoding.UTF8.GetBytes(_configuredCode);
        var actual = Encoding.UTF8.GetBytes(requestCode?.Trim() ?? string.Empty);
        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }

    private static Dictionary<string, string[]> Error(string field, string code) =>
        new() { [field] = [code] };
}
