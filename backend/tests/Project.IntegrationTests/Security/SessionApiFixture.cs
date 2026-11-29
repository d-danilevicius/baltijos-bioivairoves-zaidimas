using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Project.Api.Entities;
using Project.IntegrationTests.Login;

namespace Project.IntegrationTests.Security;

// Adds a test-only path that signs a user in like an older version of the application,
// without the session start time, to prove that such a cookie is rejected.
public class SessionApiFixture : LoginApiFixture
{
    public const string SignInWithoutStartTimePath = "/test/sign-in-without-start-time";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureServices(services => services.AddTransient<IStartupFilter, SignInWithoutStartTimeFilter>());
    }

    private sealed class SignInWithoutStartTimeFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(async (context, nextMiddleware) =>
            {
                if (context.Request.Path != SignInWithoutStartTimePath)
                {
                    await nextMiddleware();
                    return;
                }

                await SignInAsync(context);
            });
            next(app);
        };

        private static async Task SignInAsync(HttpContext context)
        {
            var userManager = context.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
            var signInManager = context.RequestServices.GetRequiredService<SignInManager<ApplicationUser>>();
            var user = await userManager.FindByEmailAsync(context.Request.Query["email"]!);
            await signInManager.SignInAsync(user!, isPersistent: false);
            context.Response.StatusCode = StatusCodes.Status204NoContent;
        }
    }
}
