using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Project.IntegrationTests.Login;

namespace Project.IntegrationTests.Security;

// Every application instance of this fixture uses the same temporary key folder
public class DataProtectionApiFixture : LoginApiFixture
{
    public string KeysPath { get; } = Path.Combine(Path.GetTempPath(), "dp-keys-" + Guid.NewGuid().ToString("N"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["DataProtection:KeysPath"] = KeysPath
        }));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(KeysPath)) Directory.Delete(KeysPath, recursive: true);
    }
}
