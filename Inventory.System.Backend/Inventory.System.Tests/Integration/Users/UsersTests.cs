using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Inventory.System.Domain.Entities;
using Inventory.System.Domain.Enums;
using Inventory.System.Tests.Integration.Auth;
using Inventory.System.Tests.Integration.Infrastructure;

namespace Inventory.System.Tests.Integration.Users;

public sealed class UsersTests : IntegrationTest
{
    private const string NewPassword = "OtraClave123";

    // A body with a fresh, tracked username and a matching email
    private object Body(string? username = null, string? email = null, string role = "Clerk", string? password = NewPassword)
    {
        username ??= Database.NewUsername();
        return new { username, name = "Ana", lastName = "López", email = email ?? username + "@example.com", role, password };
    }

    private static async Task<string?> CodeOf(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();

    // --- Create ---

    [Fact]
    public async Task Create_AsAdmin_Returns201_AndTheNewUserCanLogIn()
    {
        var admin = await AdminClientAsync();
        var username = Database.NewUsername();

        var response = await admin.PostAsJsonAsync("/api/users",
            new { username = $" {username} ", name = " Ana ", lastName = "López", email = username + "@example.com", role = "Administrator", password = NewPassword });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var id = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        Assert.Equal($"/api/users/{id}", response.Headers.Location?.AbsolutePath);

        var detail = await admin.GetFromJsonAsync<JsonElement>($"/api/users/{id}");
        Assert.Equal(username, detail.GetProperty("username").GetString());
        Assert.Equal("Ana", detail.GetProperty("name").GetString());
        Assert.Equal("Administrator", detail.GetProperty("role").GetString());
        Assert.True(detail.GetProperty("isActive").GetBoolean());
        Assert.False(detail.TryGetProperty("passwordHash", out _));

        Assert.Equal(HttpStatusCode.OK, (await Auth.LoginAsync(username, NewPassword)).StatusCode);
    }

    [Fact]
    public async Task Create_WithUsernameInUse_Returns409WithUsernameCode()
    {
        var existing = await Database.CreateUserAsync();
        var admin = await AdminClientAsync();

        var response = await admin.PostAsJsonAsync("/api/users", Body(username: existing.Username, email: Database.NewUsername() + "@example.com"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("user.username_already_exists", await CodeOf(response));
    }

    [Fact]
    public async Task Create_WithEmailInUse_Returns409WithEmailCode()
    {
        var existing = await Database.CreateUserAsync();
        var admin = await AdminClientAsync();

        var response = await admin.PostAsJsonAsync("/api/users", Body(email: existing.Username + "@example.com"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("user.email_already_exists", await CodeOf(response));
    }

    public static TheoryData<object> InvalidBodies => new()
    {
        new { username = "", name = "Ana", lastName = "López", email = "a@b.mx", role = "Clerk", password = NewPassword },
        new { username = new string('a', User.UsernameMaxLength + 1), name = "Ana", lastName = "López", email = "a@b.mx", role = "Clerk", password = NewPassword },
        new { username = "ana", name = "", lastName = "López", email = "a@b.mx", role = "Clerk", password = NewPassword },
        new { username = "ana", name = "Ana", lastName = new string('a', User.LastNameMaxLength + 1), email = "a@b.mx", role = "Clerk", password = NewPassword },
        new { username = "ana", name = "Ana", lastName = "López", email = "no-es-correo", role = "Clerk", password = NewPassword },
        new { username = "ana", name = "Ana", lastName = "López", email = "a@b.mx", role = "Owner", password = NewPassword },
        new { username = "ana", name = "Ana", lastName = "López", email = "a@b.mx", role = 0, password = NewPassword },
        new { username = "ana", name = "Ana", lastName = "López", email = "a@b.mx", password = NewPassword },
        new { username = "ana", name = "Ana", lastName = "López", email = "a@b.mx", role = "Clerk" },
        new { username = "ana", name = "Ana", lastName = "López", email = "a@b.mx", role = "Clerk", password = "corta" },
        new { username = "ana", name = "Ana", lastName = "López", email = "a@b.mx", role = "Clerk", password = new string('a', User.PasswordMaxLength + 1) }
    };

    [Theory]
    [MemberData(nameof(InvalidBodies))]
    public async Task Create_WithInvalidData_Returns400(object body)
    {
        var admin = await AdminClientAsync();

        var response = await admin.PostAsJsonAsync("/api/users", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // --- Permissions ---

    [Fact]
    public async Task EveryEndpoint_AsClerk_Returns403()
    {
        var target = await Database.CreateUserAsync();
        var clerk = await ClerkClientAsync();

        var responses = new[]
        {
            await clerk.GetAsync("/api/users"),
            await clerk.GetAsync($"/api/users/{target.Id}"),
            await clerk.PostAsJsonAsync("/api/users", Body()),
            await clerk.PutAsJsonAsync($"/api/users/{target.Id}", Body()),
            await clerk.PatchAsJsonAsync($"/api/users/{target.Id}/status", new { isActive = false })
        };

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode));
    }

    [Fact]
    public async Task Users_WithoutSession_Return401()
    {
        var response = await AnonymousClient().GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // --- Read ---

    [Fact]
    public async Task GetById_WhenMissing_Returns404()
    {
        var admin = await AdminClientAsync();

        var response = await admin.GetAsync("/api/users/0");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("user.not_found", await CodeOf(response));
    }

    [Fact]
    public async Task List_FiltersBySearchRoleAndStatus_AndOrdersByUsername()
    {
        var admin = await AdminClientAsync();
        // Every user created by the test database shares the prefix "t"; a unique last name isolates this test
        var lastName = "lista" + Guid.NewGuid().ToString("N")[..8];
        var ids = new List<int>();
        foreach (var (role, isActive) in new[] { ("Clerk", true), ("Clerk", true), ("Administrator", true), ("Clerk", false) })
        {
            var username = Database.NewUsername();
            var created = await admin.PostAsJsonAsync("/api/users",
                new { username, name = "Ana", lastName, email = username + "@example.com", role, password = NewPassword });
            var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
            if (!isActive) await admin.PatchAsJsonAsync($"/api/users/{id}/status", new { isActive = false });
            ids.Add(id);
        }

        var page = await admin.GetFromJsonAsync<JsonElement>(
            $"/api/users?search={lastName}&role=Clerk&isActive=true&orderBy=Username&orderDirection=Descending");

        var items = page.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(2, page.GetProperty("total").GetInt32());
        Assert.All(items, u => Assert.Equal("Clerk", u.GetProperty("role").GetString()));
        var usernames = items.Select(u => u.GetProperty("username").GetString()).ToList();
        Assert.Equal(usernames.OrderDescending(StringComparer.Ordinal), usernames);
        Assert.False(items[0].TryGetProperty("passwordHash", out _));
    }

    [Theory]
    [InlineData("orderBy=password")]
    [InlineData("role=Owner")]
    [InlineData("page=0")]
    [InlineData("pageSize=101")]
    public async Task List_WithInvalidQuery_Returns400(string query)
    {
        var admin = await AdminClientAsync();

        var response = await admin.GetAsync($"/api/users?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // --- Update ---

    [Fact]
    public async Task Update_WithoutPassword_ChangesDataAndKeepsThePassword()
    {
        var target = await Database.CreateUserAsync();
        var admin = await AdminClientAsync();
        var username = Database.NewUsername();

        var response = await admin.PutAsJsonAsync($"/api/users/{target.Id}", Body(username: username, role: "Administrator", password: null));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var detail = await admin.GetFromJsonAsync<JsonElement>($"/api/users/{target.Id}");
        Assert.Equal(username, detail.GetProperty("username").GetString());
        Assert.Equal("Administrator", detail.GetProperty("role").GetString());
        Assert.Equal(HttpStatusCode.OK, (await Auth.LoginAsync(username, target.Password)).StatusCode);
    }

    [Fact]
    public async Task Update_WithPassword_ReplacesIt()
    {
        var target = await Database.CreateUserAsync();
        var admin = await AdminClientAsync();

        await admin.PutAsJsonAsync($"/api/users/{target.Id}", Body(username: target.Username, email: target.Username + "@example.com"));

        Assert.Equal(HttpStatusCode.Unauthorized, (await Auth.LoginAsync(target.Username, target.Password)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Auth.LoginAsync(target.Username, NewPassword)).StatusCode);
    }

    [Fact]
    public async Task Update_KeepingItsOwnUsernameAndEmail_IsNotAConflict()
    {
        var target = await Database.CreateUserAsync();
        var admin = await AdminClientAsync();

        var response = await admin.PutAsJsonAsync($"/api/users/{target.Id}",
            Body(username: target.Username, email: target.Username + "@example.com", password: null));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Update_WithUsernameOrEmailOfAnotherUser_Returns409WithMatchingCode()
    {
        var target = await Database.CreateUserAsync();
        var other = await Database.CreateUserAsync();
        var admin = await AdminClientAsync();

        var usernameTaken = await admin.PutAsJsonAsync($"/api/users/{target.Id}", Body(username: other.Username, password: null));
        var emailTaken = await admin.PutAsJsonAsync($"/api/users/{target.Id}", Body(email: other.Username + "@example.com", password: null));

        Assert.Equal(HttpStatusCode.Conflict, usernameTaken.StatusCode);
        Assert.Equal("user.username_already_exists", await CodeOf(usernameTaken));
        Assert.Equal(HttpStatusCode.Conflict, emailTaken.StatusCode);
        Assert.Equal("user.email_already_exists", await CodeOf(emailTaken));
    }

    [Fact]
    public async Task Update_WhenMissing_Returns404()
    {
        var admin = await AdminClientAsync();

        var response = await admin.PutAsJsonAsync("/api/users/0", Body(password: null));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_WithShortPassword_Returns400()
    {
        var target = await Database.CreateUserAsync();
        var admin = await AdminClientAsync();

        var response = await admin.PutAsJsonAsync($"/api/users/{target.Id}", Body(password: "corta"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_RemovingOwnAdminRole_Returns409()
    {
        var me = await Database.CreateUserAsync(role: UserRole.Administrator);
        var admin = await SignedInClientAsync(me);

        var response = await admin.PutAsJsonAsync($"/api/users/{me.Id}",
            Body(username: me.Username, email: me.Username + "@example.com", role: "Clerk", password: null));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("user.cannot_remove_own_admin_role", await CodeOf(response));
    }

    // --- Status ---

    [Fact]
    public async Task Deactivate_BlocksLoginAndRefresh_AndReactivateAllowsLoginAgain()
    {
        var target = await Database.CreateUserAsync();
        var cookie = await Auth.LoginForCookieAsync(target);
        var admin = await AdminClientAsync();

        var off = await admin.PatchAsJsonAsync($"/api/users/{target.Id}/status", new { isActive = false });

        Assert.Equal(HttpStatusCode.NoContent, off.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Auth.RefreshAsync(cookie)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Auth.LoginAsync(target.Username, target.Password)).StatusCode);
        var openSessions = (long)(await Database.ScalarAsync(
            "SELECT COUNT(*) FROM user_sessions WHERE user_id = $1 AND revoked_at IS NULL", target.Id))!;
        Assert.Equal(0, openSessions);

        var on = await admin.PatchAsJsonAsync($"/api/users/{target.Id}/status", new { isActive = true });

        Assert.Equal(HttpStatusCode.NoContent, on.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Auth.LoginAsync(target.Username, target.Password)).StatusCode);
    }

    [Fact]
    public async Task Deactivate_Self_Returns409()
    {
        var me = await Database.CreateUserAsync(role: UserRole.Administrator);
        var admin = await SignedInClientAsync(me);

        var response = await admin.PatchAsJsonAsync($"/api/users/{me.Id}/status", new { isActive = false });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("user.cannot_deactivate_self", await CodeOf(response));
    }

    [Fact]
    public async Task SetStatus_WithoutIsActive_Returns400()
    {
        var target = await Database.CreateUserAsync();
        var admin = await AdminClientAsync();

        var response = await admin.PatchAsJsonAsync($"/api/users/{target.Id}/status", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SetStatus_WhenMissing_Returns404()
    {
        var admin = await AdminClientAsync();

        var response = await admin.PatchAsJsonAsync("/api/users/0/status", new { isActive = false });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
