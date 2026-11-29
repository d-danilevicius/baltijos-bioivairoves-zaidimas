namespace Project.Api.Security;

public static class ProductionConfigurationCheck
{
    private const string KeysPathSetting = "DataProtection:KeysPath";
    private const string AllowedHostsSetting = "AllowedHosts";

    // FR-011, FR-012: the production environment does not start with an unusable key folder or open host names.
    // The messages name the setting and never its value.
    public static void Validate(IConfiguration configuration, IHostEnvironment environment)
    {
        if (!environment.IsProduction())
        {
            return;
        }

        CheckKeysFolder(configuration[KeysPathSetting]);
        CheckAllowedHosts(configuration[AllowedHostsSetting]);
    }

    private static void CheckKeysFolder(string? keysPath)
    {
        if (string.IsNullOrWhiteSpace(keysPath))
        {
            throw new InvalidOperationException($"{KeysPathSetting} must be set in the production environment.");
        }

        try
        {
            Directory.CreateDirectory(keysPath);
            var testFile = Path.Combine(keysPath, ".write-test-" + Guid.NewGuid().ToString("N"));
            File.WriteAllText(testFile, string.Empty);
            File.Delete(testFile);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            throw new InvalidOperationException($"{KeysPathSetting} must be a folder that the application can create and write to.", exception);
        }
    }

    private static void CheckAllowedHosts(string? allowedHosts)
    {
        var hosts = (allowedHosts ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (hosts.Length == 0 || hosts.Any(host => host.Contains('*')))
        {
            throw new InvalidOperationException($"{AllowedHostsSetting} must list the host names of the production environment without '*'.");
        }
    }
}
