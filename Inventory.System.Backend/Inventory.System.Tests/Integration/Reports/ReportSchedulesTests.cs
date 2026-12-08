using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ClosedXML.Excel;
using Inventory.System.Domain.Enums;
using Inventory.System.Tests.Integration.Infrastructure;

namespace Inventory.System.Tests.Integration.Reports;

// The database holds one schedule per frequency, so every test that uses the table is in this class: xUnit runs them one by one.
public sealed class ReportSchedulesTests : IntegrationTest
{
    private const string Url = "/api/report-schedules";
    private const string TimeZone = "America/Mexico_City";

    // Interrupted runs leave schedules behind, and their frequencies would be taken
    public override async Task InitializeAsync() => await Database.ExecuteAsync("DELETE FROM report_schedules");

    private static object Schedule(string frequency) => new { frequency, timeZone = TimeZone };

    private static async Task<Guid> CreateAsync(HttpClient client, string frequency = "Daily")
    {
        var response = await client.PostAsJsonAsync(Url, Schedule(frequency));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static async Task<JsonElement> GetAsync(HttpClient client, Guid id) =>
        (await client.GetFromJsonAsync<JsonElement>(Url)).EnumerateArray().Single(s => s.GetProperty("id").GetGuid() == id);

    private static async Task<string?> CodeOf(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();

    // Due three days ago, with the failure of a previous run
    private Task MakeOverdueWithFailureAsync(Guid id) => Database.ExecuteAsync(
        "UPDATE report_schedules SET next_run_at = NOW() - INTERVAL '3 days', last_failed_at = NOW(), last_error = 'Falló' WHERE id = $1", id);

    private static void AssertFutureRunWithoutFailure(JsonElement schedule)
    {
        Assert.True(schedule.GetProperty("nextRunAt").GetDateTimeOffset() > DateTimeOffset.UtcNow);
        Assert.Equal(JsonValueKind.Null, schedule.GetProperty("lastFailedAt").ValueKind);
        Assert.Equal(JsonValueKind.Null, schedule.GetProperty("lastError").ValueKind);
    }

    [Fact]
    public async Task Create_ThenList_ReturnsItActiveWithAFutureRun()
    {
        var admin = await AdminClientAsync();

        var schedule = await GetAsync(admin, await CreateAsync(admin, "Weekly"));

        Assert.Equal("Weekly", schedule.GetProperty("frequency").GetString());
        Assert.Equal(TimeZone, schedule.GetProperty("timeZone").GetString());
        Assert.True(schedule.GetProperty("isActive").GetBoolean());
        AssertFutureRunWithoutFailure(schedule);
    }

    [Fact]
    public async Task Save_WithAFrequencyInUse_Returns409()
    {
        var admin = await AdminClientAsync();
        await CreateAsync(admin, "Daily");
        var monthly = await CreateAsync(admin, "Monthly");

        var created = await admin.PostAsJsonAsync(Url, Schedule("Daily"));
        var updated = await admin.PutAsJsonAsync($"{Url}/{monthly}", Schedule("Daily"));

        Assert.Equal((HttpStatusCode.Conflict, HttpStatusCode.Conflict), (created.StatusCode, updated.StatusCode));
        Assert.Equal("report_schedule.frequency_already_exists", await CodeOf(created));
        Assert.Equal("report_schedule.frequency_already_exists", await CodeOf(updated));
    }

    [Theory]
    [InlineData("""{"frequency":"Hourly","timeZone":"America/Mexico_City"}""")]
    [InlineData("""{"frequency":0,"timeZone":"America/Mexico_City"}""")]
    [InlineData("""{"timeZone":"America/Mexico_City"}""")]
    [InlineData("""{"frequency":"Daily","timeZone":""}""")]
    [InlineData("""{"frequency":"Daily","timeZone":"Mars/Base"}""")]
    [InlineData("""{"frequency":"Daily"}""")]
    public async Task Create_WithInvalidData_Returns400(string body)
    {
        var admin = await AdminClientAsync();

        var response = await admin.PostAsync(Url, new StringContent(body, global::System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_RecalculatesTheNextRun_AndClearsTheFailure()
    {
        var admin = await AdminClientAsync();
        var id = await CreateAsync(admin);
        await MakeOverdueWithFailureAsync(id);

        var response = await admin.PutAsJsonAsync($"{Url}/{id}", Schedule("Monthly"));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var schedule = await GetAsync(admin, id);
        Assert.Equal("Monthly", schedule.GetProperty("frequency").GetString());
        AssertFutureRunWithoutFailure(schedule);
    }

    [Fact]
    public async Task Update_AnInactiveSchedule_KeepsItInactive()
    {
        var admin = await AdminClientAsync();
        var id = await CreateAsync(admin);
        await admin.PatchAsJsonAsync($"{Url}/{id}/status", new { isActive = false });

        await admin.PutAsJsonAsync($"{Url}/{id}", Schedule("Weekly"));

        Assert.False((await GetAsync(admin, id)).GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task Reactivate_StartsFromNow_AndClearsTheFailure()
    {
        var admin = await AdminClientAsync();
        var id = await CreateAsync(admin);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PatchAsJsonAsync($"{Url}/{id}/status", new { isActive = false })).StatusCode);
        Assert.False((await GetAsync(admin, id)).GetProperty("isActive").GetBoolean());
        await MakeOverdueWithFailureAsync(id);

        await admin.PatchAsJsonAsync($"{Url}/{id}/status", new { isActive = true });

        var schedule = await GetAsync(admin, id);
        Assert.True(schedule.GetProperty("isActive").GetBoolean());
        AssertFutureRunWithoutFailure(schedule);
    }

    [Fact]
    public async Task Activate_WhenAlreadyActive_KeepsThePendingRun()
    {
        var admin = await AdminClientAsync();
        var id = await CreateAsync(admin);
        await MakeOverdueWithFailureAsync(id);

        var response = await admin.PatchAsJsonAsync($"{Url}/{id}/status", new { isActive = true });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var schedule = await GetAsync(admin, id);
        Assert.True(schedule.GetProperty("nextRunAt").GetDateTimeOffset() < DateTimeOffset.UtcNow);
        Assert.Equal("Falló", schedule.GetProperty("lastError").GetString());
    }

    [Fact]
    public async Task UpdateAndStatus_OfAMissingSchedule_Return404()
    {
        var admin = await AdminClientAsync();

        var updated = await admin.PutAsJsonAsync($"{Url}/{Guid.NewGuid()}", Schedule("Daily"));
        var status = await admin.PatchAsJsonAsync($"{Url}/{Guid.NewGuid()}/status", new { isActive = false });

        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NotFound), (updated.StatusCode, status.StatusCode));
        Assert.Equal("report_schedule.not_found", await CodeOf(updated));
    }

    // --- Run ---

    private static HttpRequestMessage RunRequest(string? key = ApiFactory.ReportRunKey)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, Url + "/run");
        if (key is not null)
        {
            request.Headers.Add("X-Report-Key", key);
        }

        return request;
    }

    private async Task<(HttpStatusCode Status, int Sent, int Failed)> RunAsync()
    {
        var response = await AnonymousClient().SendAsync(RunRequest());
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return (response.StatusCode, body.GetProperty("sent").GetInt32(), body.GetProperty("failed").GetInt32());
    }

    // Start of a local day in Mexico City, as a UTC instant
    private static DateTimeOffset StartOfDay(int daysAgo = 0)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(TimeZone);
        return TimeZoneInfo.ConvertTimeToUtc(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone).Date.AddDays(-daysAgo), zone);
    }

    private async Task<Guid> CreateDueAsync(HttpClient admin)
    {
        var id = await CreateAsync(admin);
        await Database.ExecuteAsync("UPDATE report_schedules SET next_run_at = $2 WHERE id = $1", id, StartOfDay());
        return id;
    }

    [Fact]
    public async Task Run_SendsTheReportToActiveAdministratorsOnly()
    {
        var active = await Database.CreateUserAsync(role: UserRole.Administrator);
        var inactive = await Database.CreateUserAsync(isActive: false, role: UserRole.Administrator);
        var clerk = await Database.CreateUserAsync(role: UserRole.Clerk);
        var admin = await SignedInClientAsync(active);
        var id = await CreateDueAsync(admin);

        Assert.Equal((HttpStatusCode.OK, 1, 0), await RunAsync());

        var recipients = Assert.Single(Emails.Sent).Recipients;
        Assert.Contains(active.Username + "@example.com", recipients);
        Assert.DoesNotContain(inactive.Username + "@example.com", recipients);
        Assert.DoesNotContain(clerk.Username + "@example.com", recipients);
        AssertFutureRunWithoutFailure(await GetAsync(admin, id));
    }

    [Fact]
    public async Task Run_IncludesOnlyTheMovementsOfTheLocalPeriod()
    {
        var user = await Database.CreateUserAsync(role: UserRole.Administrator);
        await CreateDueAsync(await SignedInClientAsync(user));
        var name = "programado-" + Guid.NewGuid().ToString("N")[..8];
        var productId = await Database.CreateProductAsync(name);
        // new_stock tells them apart in the file
        (DateTimeOffset At, int NewStock)[] movements =
        [
            (StartOfDay(1).AddSeconds(-1), 1), (StartOfDay(1), 2), (StartOfDay().AddSeconds(-1), 3), (StartOfDay(), 4)
        ];
        foreach (var (at, newStock) in movements)
        {
            await Database.ExecuteAsync(
                "INSERT INTO stock_movements (product_id, user_id, movement_type, previous_stock, new_stock, created_at) VALUES ($1, $2, 0, 0, $3, $4)",
                productId, user.Id, newStock, at);
        }

        await RunAsync();

        using var workbook = new XLWorkbook(new MemoryStream(Assert.Single(Emails.Sent).Content));
        var stocks = workbook.Worksheet(1).RowsUsed().Where(row => row.Cell(2).GetString() == name).Select(row => row.Cell(7).GetValue<int>());
        Assert.Equal([2, 3], stocks.Order());
    }

    [Fact]
    public async Task Run_Twice_SendsOnce()
    {
        await CreateDueAsync(await AdminClientAsync());

        Assert.Equal((HttpStatusCode.OK, 1, 0), await RunAsync());
        Assert.Equal((HttpStatusCode.OK, 0, 0), await RunAsync());

        Assert.Single(Emails.Sent);
    }

    [Fact]
    public async Task Run_WhileAnotherIsSending_SkipsTheSchedule()
    {
        await CreateDueAsync(await AdminClientAsync());
        var (sending, release) = HoldEmails();

        var first = RunAsync();
        await sending.WaitAsync(TimeSpan.FromSeconds(30));
        var second = await RunAsync();
        release();

        Assert.Equal((HttpStatusCode.OK, 0, 0), second);
        Assert.Equal((HttpStatusCode.OK, 1, 0), await first);
        Assert.Single(Emails.Sent);
    }

    [Fact]
    public async Task Run_SkipsInactiveSchedules()
    {
        var admin = await AdminClientAsync();
        var id = await CreateAsync(admin);
        await admin.PatchAsJsonAsync($"{Url}/{id}/status", new { isActive = false });
        await MakeOverdueWithFailureAsync(id);

        Assert.Equal((HttpStatusCode.OK, 0, 0), await RunAsync());
        Assert.Empty(Emails.Sent);
    }

    [Fact]
    public async Task Run_WhenTheEmailFails_Returns500_SavesTheFailure_AndSendsItNextTime()
    {
        var admin = await AdminClientAsync();
        var id = await CreateDueAsync(admin);
        Emails.FailNext(2);

        Assert.Equal((HttpStatusCode.InternalServerError, 0, 1), await RunAsync());
        var failed = await GetAsync(admin, id);
        Assert.Equal("No se pudo enviar el correo.", failed.GetProperty("lastError").GetString());
        Assert.NotEqual(JsonValueKind.Null, failed.GetProperty("lastFailedAt").ValueKind);
        Assert.Equal(StartOfDay(), failed.GetProperty("nextRunAt").GetDateTimeOffset());

        Assert.Equal((HttpStatusCode.OK, 1, 0), await RunAsync());
        AssertFutureRunWithoutFailure(await GetAsync(admin, id));
    }

    [Fact]
    public async Task Fail_AfterTheScheduleWasEdited_ChangesNothing()
    {
        var admin = await AdminClientAsync();
        var id = await CreateAsync(admin);

        await Database.ExecuteAsync("SELECT fail_report_schedule_run($1, NOW(), 'Falló')", id);

        AssertFutureRunWithoutFailure(await GetAsync(admin, id));
    }

    [Fact]
    public async Task Run_WhenTheCallerDisconnects_StillFinishes()
    {
        var admin = await AdminClientAsync();
        var id = await CreateDueAsync(admin);
        var (sending, release) = HoldEmails();
        using var caller = new CancellationTokenSource();

        var run = AnonymousClient().SendAsync(RunRequest(), caller.Token);
        await sending.WaitAsync(TimeSpan.FromSeconds(30));
        await caller.CancelAsync();
        // Before waiting for the answer: the test server only gives up on the request when the action ends
        release();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);

        for (var i = 0; i < 100 && (await GetAsync(admin, id)).GetProperty("nextRunAt").GetDateTimeOffset() < DateTimeOffset.UtcNow; i++)
        {
            await Task.Delay(100);
        }

        AssertFutureRunWithoutFailure(await GetAsync(admin, id));
        Assert.Single(Emails.Sent);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("another-key-with-more-than-32-characters")]
    public async Task Run_WithAMissingOrWrongKey_Returns401_AndSendsNothing(string? key)
    {
        var admin = await AdminClientAsync();
        await CreateDueAsync(admin);

        // The session of an administrator does not replace the key
        Assert.Equal(HttpStatusCode.Unauthorized, (await AnonymousClient().SendAsync(RunRequest(key))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await admin.SendAsync(RunRequest(key))).StatusCode);
        Assert.Empty(Emails.Sent);
    }

    [Fact]
    public async Task Run_OverTheLimitPerIp_Returns429()
    {
        for (var i = 0; i < 10; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await AnonymousClient().SendAsync(RunRequest("wrong"))).StatusCode);
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, (await AnonymousClient().SendAsync(RunRequest())).StatusCode);
    }

    // Emails wait until release is called; sending ends when the first one is waiting
    private (Task Sending, Action Release) HoldEmails()
    {
        var sending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Emails.BeforeSend = () =>
        {
            sending.TrySetResult();
            return release.Task;
        };
        return (sending.Task, release.SetResult);
    }

    // --- Permissions ---

    private static async Task<HttpStatusCode[]> CallEveryEndpointAsync(HttpClient client) =>
    [
        (await client.GetAsync(Url)).StatusCode,
        (await client.PostAsJsonAsync(Url, Schedule("Daily"))).StatusCode,
        (await client.PutAsJsonAsync($"{Url}/{Guid.NewGuid()}", Schedule("Daily"))).StatusCode,
        (await client.PatchAsJsonAsync($"{Url}/{Guid.NewGuid()}/status", new { isActive = true })).StatusCode
    ];

    [Fact]
    public async Task Endpoints_AsClerk_Return403() =>
        Assert.All(await CallEveryEndpointAsync(await ClerkClientAsync()), status => Assert.Equal(HttpStatusCode.Forbidden, status));

    [Fact]
    public async Task Endpoints_WithoutSession_Return401() =>
        Assert.All(await CallEveryEndpointAsync(AnonymousClient()), status => Assert.Equal(HttpStatusCode.Unauthorized, status));
}
