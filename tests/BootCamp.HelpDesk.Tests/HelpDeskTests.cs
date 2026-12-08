using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BootCamp.HelpDesk.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BootCamp.HelpDesk.Tests;

public sealed class HelpDeskTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("helpdesk-test-").FullName;
    private static readonly string Password = "test-" + Guid.NewGuid().ToString("N");

    [Fact]
    public async Task LoginChecksPasswordAndRejectsDisabledCookie()
    {
        using var app = Start();
        using var anonymous = Client(app);
        await Expect(await anonymous.GetAsync("/api/tickets"), HttpStatusCode.Unauthorized);
        await Expect(await anonymous.GetAsync("/"), HttpStatusCode.Redirect);
        await Expect(await anonymous.PostAsJsonAsync("/api/auth/login", new { username = "admin", password = Password }),
            HttpStatusCode.BadRequest);
        await Send(anonymous, HttpMethod.Post, "/api/auth/login", new { username = "admin", password = "wrong" }, HttpStatusCode.Unauthorized);

        using var admin = await LogIn(app, "admin");
        var employee = await AddUser(admin, "employee", "Employee");
        using var employeeClient = await LogIn(app, "employee");
        using (var scope = app.Services.CreateScope())
        {
            var stored = scope.ServiceProvider.GetRequiredService<HelpDeskDbContext>().Users.Single(x => x.Username == "employee");
            Assert.NotEqual(Password, stored.PasswordHash);
            Assert.False(string.IsNullOrWhiteSpace(stored.PasswordHash));
        }
        var me = await Json(await employeeClient.GetAsync("/api/auth/me"), HttpStatusCode.OK);
        Assert.False(me.TryGetProperty("passwordHash", out _));
        await Send(admin, HttpMethod.Put, $"/api/users/{employee}", Profile(false), HttpStatusCode.OK);
        await Expect(await employeeClient.GetAsync("/api/auth/me"), HttpStatusCode.Unauthorized);
        await Send(anonymous, HttpMethod.Post, "/api/auth/login", new { username = "employee", password = Password }, HttpStatusCode.Unauthorized);
        var adminId = (await Json(await admin.GetAsync("/api/auth/me"), HttpStatusCode.OK)).GetProperty("id").GetInt32();
        await Send(admin, HttpMethod.Put, $"/api/users/{adminId}", Profile(false), HttpStatusCode.Conflict);

        await Send(admin, HttpMethod.Post, "/api/auth/logout", null, HttpStatusCode.NoContent);
        await Expect(await admin.GetAsync("/api/auth/me"), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreationValidationAndMissingTicketDoNotMutateDatabase()
    {
        using var app = Start();
        using var admin = await LogIn(app, "admin");
        await Send(admin, HttpMethod.Post, "/api/tickets", new { title = " ", description = "test" }, HttpStatusCode.BadRequest);
        await Send(admin, HttpMethod.Post, "/api/tickets", new { title = "Printer", description = "test", priority = "Emergency" }, HttpStatusCode.BadRequest);
        await Send(admin, HttpMethod.Put, "/api/tickets/999999", new { title = "Missing", version = Guid.NewGuid() }, HttpStatusCode.NotFound);
        await Expect(await admin.GetAsync("/api/tickets/999999"), HttpStatusCode.NotFound);
        using var scope = app.Services.CreateScope();
        Assert.Empty(scope.ServiceProvider.GetRequiredService<HelpDeskDbContext>().Tickets);
        var before = DateTime.UtcNow;
        var ticket = await AddTicket(admin, "Printer");
        var after = DateTime.UtcNow;
        Assert.Equal("Open", ticket.GetProperty("status").GetString());
        Assert.InRange(ticket.GetProperty("createdAt").GetDateTime(), before, after);
        Assert.Equal(DateTimeKind.Utc, ticket.GetProperty("createdAt").GetDateTime().Kind);
        Assert.Equal(JsonValueKind.Null, ticket.GetProperty("assignee").ValueKind);
    }

    [Fact]
    public async Task AssignmentStatusAndConcurrencyPersistAcrossRestart()
    {
        int id;
        int technicianId;
        using (var app = Start())
        {
            using var admin = await LogIn(app, "admin");
            technicianId = await AddUser(admin, "tech", "Technician");
            var employeeId = await AddUser(admin, "employee", "Employee");
            var ticket = await AddTicket(admin, "Printer");
            id = ticket.GetProperty("id").GetInt32();
            var version = Version(ticket);
            await Send(admin, HttpMethod.Put, $"/api/tickets/{id}/status", new { status = "InProgress", version }, HttpStatusCode.Conflict);
            await Send(admin, HttpMethod.Put, $"/api/tickets/{id}/assign", new { assigneeId = employeeId, version }, HttpStatusCode.BadRequest);
            ticket = await Send(admin, HttpMethod.Put, $"/api/tickets/{id}/assign", new { assigneeId = technicianId, version }, HttpStatusCode.OK);
            await Send(admin, HttpMethod.Put, $"/api/tickets/{id}", new { title = "Stale", version }, HttpStatusCode.Conflict);
            using var tech = await LogIn(app, "tech");
            ticket = await Send(tech, HttpMethod.Put, $"/api/tickets/{id}/status", new { status = "InProgress", version = Version(ticket) }, HttpStatusCode.OK);
            await Send(admin, HttpMethod.Put, $"/api/users/{technicianId}", Profile(false), HttpStatusCode.Conflict);
            ticket = await Send(tech, HttpMethod.Put, $"/api/tickets/{id}/status", new { status = "Closed", version = Version(ticket) }, HttpStatusCode.OK);
            Assert.Equal(JsonValueKind.String, ticket.GetProperty("closedAt").ValueKind);
            await Send(tech, HttpMethod.Put, $"/api/tickets/{id}/status", new { status = "Open", version = Version(ticket) }, HttpStatusCode.Forbidden);
        }
        using var restarted = Start();
        using var restartedAdmin = await LogIn(restarted, "admin");
        var saved = await Json(await restartedAdmin.GetAsync($"/api/tickets/{id}"), HttpStatusCode.OK);
        Assert.Equal("Closed", saved.GetProperty("status").GetString());
        Assert.Equal(technicianId, saved.GetProperty("assignee").GetProperty("id").GetInt32());
        Assert.Equal(JsonValueKind.String, saved.GetProperty("closedAt").ValueKind);
        await Send(restartedAdmin, HttpMethod.Put, $"/api/users/{technicianId}", Profile(false), HttpStatusCode.OK);
        var reopened = await Send(restartedAdmin, HttpMethod.Put, $"/api/tickets/{id}/status", new { status = "Open", version = Version(saved) }, HttpStatusCode.OK);
        Assert.Equal(JsonValueKind.Null, reopened.GetProperty("closedAt").ValueKind);
        Assert.Equal(JsonValueKind.Null, reopened.GetProperty("assignee").ValueKind);
        var edited = await Send(restartedAdmin, HttpMethod.Put, $"/api/tickets/{id}", new { title = "Edited", version = Version(reopened) }, HttpStatusCode.OK);
        Assert.Equal("Edited", edited.GetProperty("title").GetString());
        await Send(restartedAdmin, HttpMethod.Delete, $"/api/tickets/{id}?version={Version(edited)}", null, HttpStatusCode.NoContent);
        await Expect(await restartedAdmin.GetAsync($"/api/tickets/{id}"), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task RoleScopesApplyToDetailsWritesCountsAndPages()
    {
        using var app = Start();
        using var admin = await LogIn(app, "admin");
        var employeeId = await AddUser(admin, "employee", "Employee");
        var techId = await AddUser(admin, "tech", "Technician");
        using var employee = await LogIn(app, "employee");
        using var tech = await LogIn(app, "tech");
        var unrelated = (await AddTicket(admin, "Printer private")).GetProperty("id").GetInt32();
        var own = await AddTicket(employee, "Printer first");
        var ownId = own.GetProperty("id").GetInt32();
        var secondId = (await AddTicket(employee, "Printer second")).GetProperty("id").GetInt32();
        await AddTicket(employee, "Network");
        Assert.Equal(employeeId, own.GetProperty("requester").GetProperty("id").GetInt32());
        await Expect(await employee.GetAsync($"/api/tickets/{unrelated}"), HttpStatusCode.NotFound);
        await Expect(await tech.GetAsync($"/api/tickets/{ownId}"), HttpStatusCode.NotFound);
        await Send(employee, HttpMethod.Put, $"/api/tickets/{unrelated}", new { title = "No", version = Guid.NewGuid() }, HttpStatusCode.NotFound);
        await Send(employee, HttpMethod.Post, "/api/tickets", new { title = "Spoofed", description = "x", requesterId = employeeId + 1 }, HttpStatusCode.Forbidden);
        await Send(employee, HttpMethod.Put, $"/api/tickets/{ownId}/assign", new { assigneeId = techId, version = Version(own) }, HttpStatusCode.Forbidden);
        await Send(employee, HttpMethod.Put, $"/api/tickets/{ownId}", new { title = "No", assigneeId = techId, version = Version(own) }, HttpStatusCode.BadRequest);
        await Send(employee, HttpMethod.Put, "/api/users/me", new { fullName = "Test", site = "IT", role = "Admin" }, HttpStatusCode.BadRequest);
        await Expect(await employee.GetAsync("/api/users"), HttpStatusCode.Forbidden);

        var filtered = await Json(await employee.GetAsync("/api/tickets?search=printer&status=Open&pageSize=1&page=1"), HttpStatusCode.OK);
        Assert.Equal(2, filtered.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, filtered.GetProperty("totalPages").GetInt32());
        Assert.Equal(secondId, filtered.GetProperty("items")[0].GetProperty("id").GetInt32());
        var next = await Json(await employee.GetAsync("/api/tickets?search=printer&status=Open&pageSize=1&page=2"), HttpStatusCode.OK);
        Assert.Equal(ownId, next.GetProperty("items")[0].GetProperty("id").GetInt32());
        var adminFiltered = await Json(await admin.GetAsync($"/api/tickets?requesterId={employeeId}&site=IT&category=Other&priority=Normal"), HttpStatusCode.OK);
        Assert.Equal(3, adminFiltered.GetProperty("totalCount").GetInt32());
        var edited = await Send(employee, HttpMethod.Put, $"/api/tickets/{ownId}", new { title = "Updated description", version = Version(own) }, HttpStatusCode.OK);
        await Send(admin, HttpMethod.Put, $"/api/tickets/{ownId}/assign", new { assigneeId = techId, version = Version(edited) }, HttpStatusCode.OK);
        var assignedPage = await Json(await tech.GetAsync("/api/tickets"), HttpStatusCode.OK);
        Assert.Equal(1, assignedPage.GetProperty("totalCount").GetInt32());
        Assert.Equal(ownId, assignedPage.GetProperty("items")[0].GetProperty("id").GetInt32());
    }

    [Fact]
    public async Task UniqueUsernamesAndPasswordChangesAreValidated()
    {
        using var app = Start();
        using var admin = await LogIn(app, "admin");
        await AddUser(admin, "employee", "Employee");
        await Send(admin, HttpMethod.Post, "/api/users", new { username = "EMPLOYEE", password = Password, fullName = "Test", site = "IT", role = "Employee" }, HttpStatusCode.Conflict);
        using var employee = await LogIn(app, "employee");
        var replacement = "replacement-" + Guid.NewGuid().ToString("N");
        await Send(employee, HttpMethod.Put, "/api/users/me/password", new { currentPassword = "wrong", newPassword = replacement }, HttpStatusCode.BadRequest);
        await Send(employee, HttpMethod.Put, "/api/users/me/password", new { currentPassword = Password, newPassword = replacement }, HttpStatusCode.NoContent);
        using var fresh = Client(app);
        await Send(fresh, HttpMethod.Post, "/api/auth/login", new { username = "employee", password = Password }, HttpStatusCode.Unauthorized);
        await Send(fresh, HttpMethod.Post, "/api/auth/login", new { username = "employee", password = replacement }, HttpStatusCode.OK);
    }

    private WebApplicationFactory<Program> Start() => new TestHost(new Dictionary<string, string?>
    {
        ["ConnectionStrings:HelpDesk"] = $"Data Source={Path.Combine(directory, "test.db")};Foreign Keys=True;Pooling=False",
        ["HelpDesk:AdminPassword"] = Password
    });

    private sealed class TestHost(Dictionary<string, string?> settings) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(settings));
    }

    private static HttpClient Client(WebApplicationFactory<Program> app) => app.CreateClient(new()
    {
        AllowAutoRedirect = false,
        HandleCookies = true
    });

    private static async Task<HttpClient> LogIn(WebApplicationFactory<Program> app, string username)
    {
        var client = Client(app);
        await Send(client, HttpMethod.Post, "/api/auth/login", new { username, password = Password }, HttpStatusCode.OK);
        return client;
    }

    private static async Task<int> AddUser(HttpClient client, string username, string role) =>
        (await Send(client, HttpMethod.Post, "/api/users", new { username, password = Password, fullName = username, site = "IT", role },
            HttpStatusCode.Created)).GetProperty("id").GetInt32();

    private static Task<JsonElement> AddTicket(HttpClient client, string title) =>
        Send(client, HttpMethod.Post, "/api/tickets", new { title, description = "Print test" }, HttpStatusCode.Created);

    private static object Profile(bool isActive) => new { fullName = "Test user", site = "IT", isActive };
    private static Guid Version(JsonElement ticket) => ticket.GetProperty("version").GetGuid();

    private static async Task<JsonElement> Send(HttpClient client, HttpMethod method, string path, object? data, HttpStatusCode status)
    {
        var csrf = await Json(await client.GetAsync("/api/auth/csrf"), HttpStatusCode.OK);
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Add("X-CSRF-TOKEN", csrf.GetProperty("token").GetString());
        if (data is not null) request.Content = JsonContent.Create(data);
        using var response = await client.SendAsync(request);
        await Expect(response, status);
        return status == HttpStatusCode.NoContent ? default : await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<JsonElement> Json(HttpResponseMessage response, HttpStatusCode status)
    {
        using (response)
        {
            await Expect(response, status);
            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }
    }

    private static async Task Expect(HttpResponseMessage response, HttpStatusCode status)
    {
        Assert.True(status == response.StatusCode,
            $"Expected {status} but got {response.StatusCode} for {response.RequestMessage?.RequestUri}: {await response.Content.ReadAsStringAsync()}");
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);
}
