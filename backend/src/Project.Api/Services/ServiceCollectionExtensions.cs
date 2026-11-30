using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Project.Api.Authorization;
using Project.Api.Data;
using Project.Api.Entities;
using Project.Api.Security;

namespace Project.Api.Services;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddProjectIdentity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSecuritySettings(configuration);
        // A value of Registration:Open that is not a boolean stops the start; it never opens the registration (feature 028)
        services.AddOptions<RegistrationOptions>()
            .Bind(configuration.GetSection(RegistrationOptions.SectionName))
            .ValidateOnStart();

        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            // Password length according to spec
            options.Password.RequiredLength = 8;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequireDigit = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireLowercase = false;

            // Unique email
            options.User.RequireUniqueEmail = true;

            // Allowed username characters: letters, digits and underscore
            options.User.AllowedUserNameCharacters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_";
        })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();

        // FR-001: lockout values come from the validated settings
        services.AddOptions<IdentityOptions>().Configure<IOptions<LockoutSettings>>((options, lockout) =>
        {
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = lockout.Value.MaxFailedAttempts;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(lockout.Value.Minutes);
        });

        // Configure authentication cookie and TimeProvider for tests
        services.AddAuthenticationCookieConfiguration();

        // Role policies: Student, Teacher, Administrator
        services.AddRolePolicies();

        return services;
    }

    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddSingleton<RegistrationGate>();
        services.AddScoped<IRegistrationService, RegistrationService>();
        services.AddScoped<IActionLogWriter, ActionLogWriter>();
        services.AddSingleton<AccessDeniedThrottle>();
        services.AddScoped<IAccessDeniedAudit, AccessDeniedAudit>();
        services.AddScoped<IReadinessService, ReadinessService>();
        services.AddScoped<ILoginService, LoginService>();
        services.AddSingleton<IClassCodeGenerator, ClassCodeGenerator>();
        services.AddScoped<IClassService, ClassService>();
        services.AddScoped<IClassMembershipService, ClassMembershipService>();
        services.AddSingleton(Random.Shared);
        services.AddSingleton<GbifTaskFactory>();
        services.AddSingleton<SeasonalTaskFactory>();
        services.AddScoped<IGbifTaskService, GbifTaskService>();
        services.AddScoped<IClassTaskService, ClassTaskService>();
        services.AddScoped<ITeacherTaskService, TeacherTaskService>();
        services.AddScoped<IStudentTaskService, StudentTaskService>();
        services.AddScoped<IStudentTaskDetailsService, StudentTaskDetailsService>();
        services.AddScoped<ITaskHelpService, TaskHelpService>();
        services.AddSingleton<TaskHintBuilder>();
        services.AddSingleton<PhotoPolicy>();
        services.AddScoped<ILithuanianNameService, LithuanianNameService>();
        services.AddScoped<ISubmissionService, SubmissionService>();

        return services;
    }
}
