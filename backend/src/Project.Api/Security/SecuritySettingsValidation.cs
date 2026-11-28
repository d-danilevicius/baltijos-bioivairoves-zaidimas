using Microsoft.Extensions.Options;

namespace Project.Api.Security;

// Rules between the session values (VT-002) that a single [Range] cannot check
public class SessionSettingsValidator : IValidateOptions<SessionSettings>
{
    public ValidateOptionsResult Validate(string? name, SessionSettings options)
    {
        var failures = new List<string>();

        if (options.InactivityMinutes > options.AbsoluteHours * 60)
        {
            failures.Add("Session:InactivityMinutes must not be longer than Session:AbsoluteHours.");
        }

        if (options.SecurityStampMinutes * 2 >= options.InactivityMinutes)
        {
            failures.Add("Session:SecurityStampMinutes must be shorter than half of Session:InactivityMinutes.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}

public static class SecuritySettingsExtensions
{
    public static IServiceCollection AddSecuritySettings(this IServiceCollection services, IConfiguration configuration)
    {
        AddValidated<LockoutSettings>(services, configuration, LockoutSettings.SectionName);
        AddValidated<RateLimitSettings>(services, configuration, RateLimitSettings.SectionName);
        AddValidated<SessionSettings>(services, configuration, SessionSettings.SectionName);
        AddValidated<ForwardedProxySettings>(services, configuration, ForwardedProxySettings.SectionName);
        AddValidated<DataProtectionSettings>(services, configuration, DataProtectionSettings.SectionName);

        services.AddSingleton<IValidateOptions<SessionSettings>, SessionSettingsValidator>();
        return services;
    }

    private static void AddValidated<T>(IServiceCollection services, IConfiguration configuration, string sectionName)
        where T : class
    {
        services.AddOptions<T>()
            .Bind(configuration.GetSection(sectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
    }
}
