using Inventory.System.Application;

namespace Inventory.System.Tests.Unit.Fakes;

public sealed class FakeUnitOfWork : IUnitOfWork
{
    public int Transactions { get; private set; }

    public async Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken ct = default)
    {
        Transactions++;
        await action();
    }
}
