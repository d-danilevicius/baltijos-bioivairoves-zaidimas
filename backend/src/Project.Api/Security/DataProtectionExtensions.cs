using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.Extensions.Options;

namespace Project.Api.Security;

public static class DataProtectionExtensions
{
    public const string ApplicationName = "Project.Api";

    // FR-005: the keys that protect the session cookie live in a configured folder, so a restart keeps the sessions valid.
    // The folder is read from the options when the keys are first needed, like PersistKeysToFileSystem does.
    public static IServiceCollection AddProjectDataProtection(this IServiceCollection services)
    {
        services.AddDataProtection().SetApplicationName(ApplicationName);
        services.AddOptions<KeyManagementOptions>().Configure<IOptions<DataProtectionSettings>, ILoggerFactory>(
            (options, settings, loggerFactory) =>
            {
                var keysPath = settings.Value.KeysPath;
                if (!string.IsNullOrWhiteSpace(keysPath))
                {
                    options.XmlRepository = new FileSystemXmlRepository(new DirectoryInfo(keysPath), loggerFactory);
                }
            });

        return services;
    }
}
