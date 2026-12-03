using Inventory.System.Application;
using Npgsql;

namespace Inventory.System.Infrastructure.Persistence;

public class DbSession : IUnitOfWork, IAsyncDisposable
{
    private readonly NpgsqlDataSource _dataSource;
    private NpgsqlConnection? _connection;
    private bool _disposed;

    public DbSession(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public NpgsqlTransaction? Transaction { get; private set; }

    public async ValueTask<NpgsqlConnection> GetConnectionAsync(CancellationToken ct = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_connection is null)
        {
            var connection = await _dataSource.OpenConnectionAsync(ct);
            _connection = connection;
        }

        return _connection;
    }

    public async Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken ct = default)
    {
        var connection = await GetConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        Transaction = transaction;

        try
        {
            await action();
            await transaction.CommitAsync(ct);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
        finally
        {
            Transaction = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;

        if (_connection is not null) await _connection.DisposeAsync();
        _connection = null;
    }
}
