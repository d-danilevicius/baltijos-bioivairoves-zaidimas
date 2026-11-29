using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Project.Api.DTOs.Requests;
using Xunit;

namespace Project.UnitTests.Login;

public class LoginRequestValidationTests
{
    private static List<ValidationResult> Validate(LoginRequest request)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void LoginRequest_WithEmailOf254AndPasswordOf128Characters_IsValid()
    {
        var request = new LoginRequest { Email = new string('a', 254), Password = new string('p', 128) };

        Assert.Empty(Validate(request));
    }

    [Fact]
    public void LoginRequest_WithEmailOf255Characters_IsInvalidWithTooLong()
    {
        var request = new LoginRequest { Email = new string('a', 255), Password = "Password1!" };

        var results = Validate(request);

        Assert.Contains(results, r => r.ErrorMessage == "TooLong" && r.MemberNames.Contains(nameof(LoginRequest.Email)));
    }

    [Fact]
    public void LoginRequest_WithPasswordOf129Characters_IsInvalidWithTooLong()
    {
        var request = new LoginRequest { Email = "user@example.com", Password = new string('p', 129) };

        var results = Validate(request);

        Assert.Contains(results, r => r.ErrorMessage == "TooLong" && r.MemberNames.Contains(nameof(LoginRequest.Password)));
    }

    [Fact]
    public void LoginRequest_WithEmptyValues_IsInvalidWithRequired()
    {
        var results = Validate(new LoginRequest());

        Assert.Equal(2, results.Count(r => r.ErrorMessage == "Required"));
    }
}
