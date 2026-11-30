using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Project.Api.Data;
using Project.IntegrationTests.Login;

namespace Project.IntegrationTests.Registration;

// Shared by the tests of the registration in Production (invitation code and open registration)
internal static class RegistrationTestSupport
{
    public static string Unique(string prefix) => prefix + Guid.NewGuid().ToString("N").Substring(0, 12);

    public static HttpClient CreateProductionClient(
        RegistrationApiFixture fixture,
        string keysPath,
        IReadOnlyDictionary<string, string> settings,
        List<string>? logs = null)
    {
        return fixture
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Production");
                builder.UseSetting("DataProtection:KeysPath", keysPath);
                builder.UseSetting("AllowedHosts", "localhost");
                foreach (var setting in settings)
                {
                    builder.UseSetting(setting.Key, setting.Value);
                }
                if (logs is not null)
                {
                    builder.ConfigureServices(services =>
                        services.AddLogging(b => b.AddProvider(new InMemoryLoggerProvider(logs))));
                }
            })
            .CreateClient(new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
                BaseAddress = new Uri("https://localhost")
            });
    }

    public static async Task<bool> UserExistsAsync(string connectionString, string email)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(connectionString).Options;
        using var db = new ApplicationDbContext(options);
        return await db.Users.AnyAsync(u => u.NormalizedEmail == email.ToUpperInvariant());
    }
}
