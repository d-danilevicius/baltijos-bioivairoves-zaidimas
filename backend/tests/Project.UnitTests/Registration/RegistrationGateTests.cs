using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Project.Api.DTOs.Requests;
using Project.Api.Services;
using Xunit;

namespace Project.UnitTests.Registration;

public class RegistrationGateTests
{
    private const string InviteCode = "beta-code-123";

    private sealed class TestEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "Project.Api";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static RegistrationGate CreateGate(string environment, string configuredCode, bool open = false) =>
        new(Options.Create(new RegistrationOptions { InviteCode = configuredCode, Open = open }), new TestEnvironment(environment));

    private static RegisterRequest CreateRequest(string inviteCode, bool adultConfirmed) => new()
    {
        Email = "tester@example.test",
        UserName = "tester",
        Password = "Password123",
        Role = "Teacher",
        InviteCode = inviteCode,
        AdultConfirmed = adultConfirmed
    };

    [Fact]
    public void Check_WhenNoCodeIsConfiguredOutsideProduction_AllowsRegistration()
    {
        var gate = CreateGate(Environments.Development, string.Empty);

        var errors = gate.Check(CreateRequest(string.Empty, false));

        Assert.Null(errors);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Check_WhenNoCodeIsConfiguredInProduction_ClosesRegistration(string configuredCode)
    {
        var gate = CreateGate(Environments.Production, configuredCode);

        var errors = gate.Check(CreateRequest(InviteCode, true));

        Assert.NotNull(errors);
        Assert.Equal(new[] { "Closed" }, errors["inviteCode"]);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public void Check_WhenCodeMatchesAndAdultIsConfirmed_AllowsRegistration(string environment)
    {
        var gate = CreateGate(environment, InviteCode);

        var errors = gate.Check(CreateRequest(InviteCode, true));

        Assert.Null(errors);
    }

    [Theory]
    [InlineData("wrong-code")]
    [InlineData("BETA-CODE-123")]
    [InlineData("beta-code-1234")]
    [InlineData("")]
    public void Check_WhenCodeIsWrongOrMissing_RejectsRegistrationWithInvalidCode(string requestCode)
    {
        var gate = CreateGate(Environments.Production, InviteCode);

        var errors = gate.Check(CreateRequest(requestCode, true));

        Assert.NotNull(errors);
        Assert.Equal(new[] { "Invalid" }, errors["inviteCode"]);
    }

    [Fact]
    public void Check_WhenCodeIsSetOutsideProduction_StillRequiresIt()
    {
        var gate = CreateGate(Environments.Development, InviteCode);

        var errors = gate.Check(CreateRequest("wrong-code", true));

        Assert.NotNull(errors);
        Assert.Equal(new[] { "Invalid" }, errors["inviteCode"]);
    }

    [Fact]
    public void Check_WhenAdultIsNotConfirmed_RejectsRegistration()
    {
        var gate = CreateGate(Environments.Production, InviteCode);

        var errors = gate.Check(CreateRequest(InviteCode, false));

        Assert.NotNull(errors);
        Assert.Equal(new[] { "Required" }, errors["adultConfirmed"]);
        Assert.False(errors.ContainsKey("inviteCode"));
    }

    [Fact]
    public void Check_WhenCodeIsWrongAndAdultIsNotConfirmed_ReportsOnlyTheCode()
    {
        var gate = CreateGate(Environments.Production, InviteCode);

        var errors = gate.Check(CreateRequest("wrong-code", false));

        Assert.NotNull(errors);
        Assert.Single(errors);
        Assert.True(errors.ContainsKey("inviteCode"));
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public void Check_WhenOpenAndNoCodeIsConfigured_AllowsRegistrationWithoutCodeAndConfirmation(string environment)
    {
        var gate = CreateGate(environment, string.Empty, open: true);

        var errors = gate.Check(CreateRequest(string.Empty, false));

        Assert.Null(errors);
    }

    [Theory]
    [InlineData("Production", "wrong-code", false)]
    [InlineData("Production", "", false)]
    [InlineData("Development", "wrong-code", true)]
    public void Check_WhenOpenAndACodeIsConfigured_IgnoresTheCodeAndTheAdultConfirmation(string environment, string requestCode, bool adultConfirmed)
    {
        var gate = CreateGate(environment, InviteCode, open: true);

        var errors = gate.Check(CreateRequest(requestCode, adultConfirmed));

        Assert.Null(errors);
    }

    [Fact]
    public void Check_WhenOpenIsFalseInProductionWithoutCode_ClosesRegistration()
    {
        var gate = CreateGate(Environments.Production, string.Empty, open: false);

        var errors = gate.Check(CreateRequest(string.Empty, true));

        Assert.NotNull(errors);
        Assert.Equal(new[] { "Closed" }, errors["inviteCode"]);
    }

    [Fact]
    public void Check_WhenOpenIsFalseAndACodeIsConfigured_StillRequiresTheCodeAndTheAdultConfirmation()
    {
        var gate = CreateGate(Environments.Production, InviteCode, open: false);

        var wrongCode = gate.Check(CreateRequest("wrong-code", true));
        var noConfirmation = gate.Check(CreateRequest(InviteCode, false));

        Assert.NotNull(wrongCode);
        Assert.Equal(new[] { "Invalid" }, wrongCode["inviteCode"]);
        Assert.NotNull(noConfirmation);
        Assert.Equal(new[] { "Required" }, noConfirmation["adultConfirmed"]);
    }
}
