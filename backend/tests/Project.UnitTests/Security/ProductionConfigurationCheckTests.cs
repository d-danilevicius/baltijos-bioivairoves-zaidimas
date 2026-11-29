using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting.Internal;
using Project.Api.Security;
using Xunit;

namespace Project.UnitTests.Security;

public class ProductionConfigurationCheckTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "keys-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
        if (File.Exists(_folder)) File.Delete(_folder);
    }

    private static void Check(string environment, string? keysPath, string? allowedHosts)
    {
        var values = new Dictionary<string, string?>
        {
            ["DataProtection:KeysPath"] = keysPath,
            ["AllowedHosts"] = allowedHosts
        };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();

        ProductionConfigurationCheck.Validate(configuration, new HostingEnvironment { EnvironmentName = environment });
    }

    [Fact]
    public void Validate_InProductionWithCorrectValues_Passes()
    {
        var exception = Record.Exception(() => Check("Production", _folder, "game.example.org"));

        Assert.Null(exception);
    }

    [Fact]
    public void Validate_InProductionWithSeveralHosts_Passes()
    {
        var exception = Record.Exception(() => Check("Production", _folder, "game.example.org;www.example.org"));

        Assert.Null(exception);
    }

    [Fact]
    public void Validate_InProductionWithAMissingFolder_CreatesItAndLeavesNoTestFile()
    {
        Check("Production", _folder, "game.example.org");

        Assert.True(Directory.Exists(_folder));
        Assert.Empty(Directory.GetFileSystemEntries(_folder));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_InProductionWithoutTheKeyFolder_ThrowsAndNamesTheSetting(string? keysPath)
    {
        var exception = Assert.Throws<InvalidOperationException>(() => Check("Production", keysPath, "game.example.org"));

        Assert.Contains("DataProtection:KeysPath", exception.Message);
    }

    [Fact]
    public void Validate_InProductionWhenTheKeyPathIsAFile_ThrowsAndDoesNotShowThePath()
    {
        File.WriteAllText(_folder, "not a folder");

        var exception = Assert.Throws<InvalidOperationException>(() => Check("Production", _folder, "game.example.org"));

        Assert.Contains("DataProtection:KeysPath", exception.Message);
        Assert.DoesNotContain(_folder, exception.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("*")]
    [InlineData("example.com;*")]
    [InlineData("*.example.com")]
    public void Validate_InProductionWithAnUnsafeAllowedHosts_ThrowsAndDoesNotShowTheValue(string? allowedHosts)
    {
        var exception = Assert.Throws<InvalidOperationException>(() => Check("Production", _folder, allowedHosts));

        Assert.Contains("AllowedHosts", exception.Message);
        Assert.DoesNotContain("example.com", exception.Message);
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Testing")]
    public void Validate_OutsideProduction_PassesWithoutAnyValues(string environment)
    {
        var exception = Record.Exception(() => Check(environment, null, "*"));

        Assert.Null(exception);
    }
}
