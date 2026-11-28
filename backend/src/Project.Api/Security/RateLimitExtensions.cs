using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Project.Api.Security;

public static class RateLimitExtensions
{
    public const string ErrorCode = "TooManyRequests";

    private const string UnknownClient = "unknown";
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    // FR-003, FR-004: one fixed window per endpoint and client address; the settings are read from RateLimitSettings
    public static IServiceCollection AddRequestLimits(this IServiceCollection services)
    {
        services.AddRateLimiter(_ => { });
        services.AddOptions<RateLimiterOptions>().Configure<IOptions<RateLimitSettings>>((options, settings) =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = WriteRejectionAsync;
            options.AddPolicy(RateLimitPolicyNames.Login, context => ClientWindow(context, settings.Value.LoginPerMinute));
            options.AddPolicy(RateLimitPolicyNames.JoinClass, context => ClientWindow(context, settings.Value.JoinClassPerMinute));
            options.AddPolicy(RateLimitPolicyNames.Register, context => ClientWindow(context, settings.Value.RegisterPerMinute));
        });

        return services;
    }

    private static RateLimitPartition<string> ClientWindow(HttpContext context, int permitLimit)
    {
        var client = context.Connection.RemoteIpAddress?.ToString() ?? UnknownClient;
        return RateLimitPartition.GetFixedWindowLimiter(client, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = Window,
            QueueLimit = 0,
            AutoReplenishment = true
        });
    }

    private static ValueTask WriteRejectionAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var delay) ? delay : Window;
        var response = context.HttpContext.Response;
        response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

        var details = new ValidationProblemDetails(new Dictionary<string, string[]> { [""] = [ErrorCode] })
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Too many requests"
        };
        return new ValueTask(response.WriteAsJsonAsync(details, options: null, contentType: "application/problem+json", cancellationToken));
    }
}
