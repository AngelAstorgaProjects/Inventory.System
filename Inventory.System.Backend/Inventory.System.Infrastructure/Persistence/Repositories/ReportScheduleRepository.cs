using Inventory.System.Application.Common.Enums;
using Inventory.System.Application.Common.Models.ReportModels;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Domain.Enums;
using Npgsql;

namespace Inventory.System.Infrastructure.Persistence.Repositories;

public class ReportScheduleRepository : IReportScheduleRepository
{
    // The only report type for now
    private const string StockMovementsReport = "StockMovements";

    private readonly DbSession _dbSession;

    public ReportScheduleRepository(DbSession dbSession)
    {
        _dbSession = dbSession;
    }

    public async Task<IReadOnlyList<ReportSchedule>> GetReportSchedulesAsync()
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT * FROM get_report_schedules()", connection);
        await using var reader = await command.ExecuteReaderAsync();

        var schedules = new List<ReportSchedule>();
        while (await reader.ReadAsync())
        {
            schedules.Add(ReadSchedule(reader));
        }

        return schedules;
    }

    public async Task<ReportSchedule?> GetReportScheduleByIdAsync(Guid id)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT * FROM get_report_schedule_by_id(@id)", connection);
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadSchedule(reader) : null;
    }

    public async Task<Guid?> CreateReportScheduleAsync(int userId, SaveReportScheduleCommand schedule, DateTimeOffset nextRunAt)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT create_report_schedule(@user_id, @report_type, @cron_expression, @time_zone, @next_run_at)", connection);
        command.Parameters.AddWithValue("user_id", userId);
        command.Parameters.AddWithValue("report_type", StockMovementsReport);
        command.Parameters.AddWithValue("cron_expression", ToCron(schedule.Frequency));
        command.Parameters.AddWithValue("time_zone", schedule.TimeZone);
        command.Parameters.AddWithValue("next_run_at", nextRunAt);

        try
        {
            return (Guid)(await command.ExecuteScalarAsync())!;
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return null;
        }
    }

    public async Task<SaveReportScheduleResult> UpdateReportScheduleAsync(Guid id, SaveReportScheduleCommand schedule, DateTimeOffset nextRunAt)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT update_report_schedule(@id, @cron_expression, @time_zone, @next_run_at)", connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("cron_expression", ToCron(schedule.Frequency));
        command.Parameters.AddWithValue("time_zone", schedule.TimeZone);
        command.Parameters.AddWithValue("next_run_at", nextRunAt);

        try
        {
            return (bool)(await command.ExecuteScalarAsync())! ? SaveReportScheduleResult.Saved : SaveReportScheduleResult.NotFound;
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return SaveReportScheduleResult.FrequencyConflict;
        }
    }

    public async Task<bool> SetReportScheduleIsActiveAsync(Guid id, bool isActive, DateTimeOffset nextRunAt)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT set_report_schedule_is_active(@id, @is_active, @next_run_at)", connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("is_active", isActive);
        command.Parameters.AddWithValue("next_run_at", nextRunAt);
        return (bool)(await command.ExecuteScalarAsync())!;
    }

    public async Task<IReadOnlyList<Guid>> GetDueReportScheduleIdsAsync(DateTimeOffset now)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT id FROM get_due_report_schedule_ids(@now)", connection);
        command.Parameters.AddWithValue("now", now);
        await using var reader = await command.ExecuteReaderAsync();

        var ids = new List<Guid>();
        while (await reader.ReadAsync())
        {
            ids.Add(reader.GetGuid(0));
        }

        return ids;
    }

    public async Task<ReportSchedule?> LockDueReportScheduleAsync(Guid id, DateTimeOffset now)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT * FROM lock_due_report_schedule(@id, @now)", connection, _dbSession.Transaction);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("now", now);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadSchedule(reader) : null;
    }

    public async Task CompleteReportScheduleRunAsync(Guid id, DateTimeOffset nextRunAt)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT complete_report_schedule_run(@id, @next_run_at)", connection, _dbSession.Transaction);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("next_run_at", nextRunAt);
        await command.ExecuteNonQueryAsync();
    }

    public async Task FailReportScheduleRunAsync(Guid id, DateTimeOffset failedAt, string error)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT fail_report_schedule_run(@id, @failed_at, @error)", connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("failed_at", failedAt);
        command.Parameters.AddWithValue("error", error);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<IReadOnlyList<string>> GetActiveAdministratorEmailsAsync()
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT email FROM get_active_administrator_emails()", connection, _dbSession.Transaction);
        await using var reader = await command.ExecuteReaderAsync();

        var emails = new List<string>();
        while (await reader.ReadAsync())
        {
            emails.Add(reader.GetString(0));
        }

        return emails;
    }

    private static ReportSchedule ReadSchedule(NpgsqlDataReader reader)
    {
        var lastFailedAt = reader.GetOrdinal("last_failed_at");
        var lastError = reader.GetOrdinal("last_error");
        return new ReportSchedule(
            reader.GetGuid(reader.GetOrdinal("id")),
            reader.GetInt32(reader.GetOrdinal("user_id")),
            ToFrequency(reader.GetString(reader.GetOrdinal("cron_expression"))),
            reader.GetString(reader.GetOrdinal("time_zone")),
            reader.GetBoolean(reader.GetOrdinal("is_active")),
            reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("next_run_at")),
            reader.IsDBNull(lastFailedAt) ? null : reader.GetFieldValue<DateTimeOffset>(lastFailedAt),
            reader.IsDBNull(lastError) ? null : reader.GetString(lastError));
    }

    // The table stores the frequency as cron; these are the only expressions the API writes
    private static string ToCron(ReportFrequency frequency) => frequency switch
    {
        ReportFrequency.Daily => "0 0 * * *",
        ReportFrequency.Weekly => "0 0 * * 1",
        ReportFrequency.Monthly => "0 0 1 * *",
        _ => throw new ArgumentOutOfRangeException(nameof(frequency))
    };

    private static ReportFrequency ToFrequency(string cron) => Enum.GetValues<ReportFrequency>().Single(f => ToCron(f) == cron);
}
