using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Project.Api.Data;
using Project.Api.Entities;
using Project.IntegrationTests.Login;
using Xunit;

namespace Project.IntegrationTests.Security;

public class AccessDeniedAuditTests : IClassFixture<LoginApiFixture>
{
    private const string Password = "StrongPass123";

    private readonly LoginApiFixture _fixture;

    public AccessDeniedAuditTests(LoginApiFixture fixture)
    {
        _fixture = fixture;
    }

    private sealed record TestUser(HttpClient Client, LoginTestHelper Helper, string Id);

    private async Task<TestUser> LoginAsync(string role)
    {
        var client = _fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
        var helper = new LoginTestHelper(_fixture, client);
        var email = LoginTestHelper.Unique("e") + "@example.com";
        var id = await helper.CreateUserAsync(email, LoginTestHelper.Unique("u"), Password, role: role);
        (await helper.LoginAsync(email, Password)).EnsureSuccessStatusCode();
        return new TestUser(client, helper, id);
    }

    private static async Task<HttpResponseMessage> SendAsync(TestUser user, HttpMethod method, string url, object? body = null)
    {
        var message = new HttpRequestMessage(method, url);
        message.Headers.Add("X-CSRF-TOKEN", await user.Helper.GetCsrfTokenAsync());
        if (body is not null) message.Content = JsonContent.Create(body);
        return await user.Client.SendAsync(message);
    }

    private async Task<ActionLog[]> DeniedEntriesAsync(string? userId)
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.ActionLogs
            .Where(entry => entry.UserId == userId && entry.Action == ActionName.Access.Denied)
            .ToArrayAsync();
    }

    private static async Task<string> CreateClassAsync(TestUser teacher)
    {
        var response = await SendAsync(teacher, HttpMethod.Post, "/api/classes", new { name = "7a" });
        response.EnsureSuccessStatusCode();
        var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        return json.GetProperty("id").GetString()!;
    }

    [Fact]
    public async Task StudentOnATeacherEndpoint_Returns403AndWritesOneAccessDeniedEntry()
    {
        var student = await LoginAsync(RoleName.Student);

        var response = await SendAsync(student, HttpMethod.Post, "/api/classes", new { name = "7a" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var entry = Assert.Single(await DeniedEntriesAsync(student.Id));
        Assert.Equal(student.Id, entry.UserId);
        Assert.Equal(ActionName.Access.Denied, entry.Action);
    }

    [Fact]
    public async Task TeacherOnAStudentEndpoint_Returns403AndWritesOneAccessDeniedEntry()
    {
        var teacher = await LoginAsync(RoleName.Teacher);

        var response = await teacher.Client.GetAsync("/api/my/tasks");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Single(await DeniedEntriesAsync(teacher.Id));
    }

    [Fact]
    public async Task TeacherOnAForeignClass_Returns403AndWritesOneAccessDeniedEntry()
    {
        var owner = await LoginAsync(RoleName.Teacher);
        var other = await LoginAsync(RoleName.Teacher);
        var classId = await CreateClassAsync(owner);

        var response = await SendAsync(other, HttpMethod.Delete, $"/api/classes/{classId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Single(await DeniedEntriesAsync(other.Id));
        Assert.Empty(await DeniedEntriesAsync(owner.Id));
    }

    [Fact]
    public async Task StudentOnALockedTask_Returns403AndWritesOneAccessDeniedEntry()
    {
        var teacher = await LoginAsync(RoleName.Teacher);
        var student = await LoginAsync(RoleName.Student);
        var created = await SendAsync(teacher, HttpMethod.Post, "/api/classes", new { name = "7a" });
        var classJson = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement;
        var classId = classJson.GetProperty("id").GetString()!;
        (await SendAsync(student, HttpMethod.Post, "/api/classes/join", new { code = classJson.GetProperty("code").GetString(), confirmChange = false })).EnsureSuccessStatusCode();
        await CreateTaskAsync(teacher, classId, 1);
        var lockedTaskId = await CreateTaskAsync(teacher, classId, 2);

        var response = await student.Client.GetAsync($"/api/my/tasks/{lockedTaskId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Single(await DeniedEntriesAsync(student.Id));
    }

    [Fact]
    public async Task TenDeniedRequestsInAMinute_WriteOneEntryAndAnotherAfterAMinute()
    {
        var student = await LoginAsync(RoleName.Student);

        for (var i = 0; i < 10; i++)
        {
            var response = await SendAsync(student, HttpMethod.Post, "/api/classes", new { name = "7a" });
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        Assert.Single(await DeniedEntriesAsync(student.Id));

        _fixture.TestTimeProvider.Advance(TimeSpan.FromMinutes(1));
        await SendAsync(student, HttpMethod.Post, "/api/classes", new { name = "7a" });

        Assert.Equal(2, (await DeniedEntriesAsync(student.Id)).Length);
    }

    [Fact]
    public async Task Visitor_Returns401WithTheUnauthenticatedBodyAndWritesNoEntry()
    {
        var visitor = _fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });

        var response = await visitor.GetAsync("/api/classes");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        var codes = body.GetProperty("errors").GetProperty("").EnumerateArray().Select(e => e.GetString());
        Assert.Contains("Unauthenticated", codes);
        Assert.Empty(await DeniedEntriesAsync(null));
    }

    private static async Task<string> CreateTaskAsync(TestUser teacher, string classId, int group)
    {
        var response = await SendAsync(teacher, HttpMethod.Post, $"/api/classes/{classId}/tasks", new
        {
            title = "Mokyklos kiemas",
            question = "Kokį paukštį matote ant stogo?",
            correctAnswer = "Žvirblis",
            difficultyGroup = group,
            noOrganismDisturbanceConfirmed = true
        });
        response.EnsureSuccessStatusCode();
        var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        return json.GetProperty("id").GetString()!;
    }
}
