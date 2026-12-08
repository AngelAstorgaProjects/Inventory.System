using Inventory.System.Application.Interfaces.Authentication;
using Inventory.System.Domain.Enums;
using Npgsql;

namespace Inventory.System.Tests.Integration.Infrastructure;

public sealed record TestUser(int Id, string Username, string Password);

public sealed class TestDatabase(NpgsqlDataSource dataSource, IHashService hashService)
{
    private const string Password = "Prueba123!";

    private readonly List<string> _barcodes = [];
    private readonly List<string> _usernames = [];

    public async Task<TestUser> CreateUserAsync(bool isActive = true, UserRole role = UserRole.Clerk)
    {
        var username = NewUsername();

        var id = (int)(await ScalarAsync(
            "INSERT INTO users (username, name, last_name, role, email, password_hash, is_active) " +
            "VALUES ($1, 'Test', 'User', $2, $3, $4, $5) RETURNING id",
            username, (short)role, username + "@example.com", hashService.HashPassword(Password), isActive))!;

        return new TestUser(id, username, Password);
    }

    // Unique per call and tracked, so CleanUpAsync removes the users created through the API too.
    public string NewUsername()
    {
        var username = "t" + Guid.NewGuid().ToString("N")[..20];
        _usernames.Add(username);
        return username;
    }

    // Unique per call and tracked, so CleanUpAsync removes the products created through the API too.
    public string NewBarcode()
    {
        var barcode = "t" + Guid.NewGuid().ToString("N")[..20];
        _barcodes.Add(barcode);
        return barcode;
    }

    public async Task<int> CreateProductAsync(string name = "Producto de prueba", decimal unitPrice = 10m, int stockQuantity = 0, bool isActive = true)
    {
        return (int)(await ScalarAsync(
            "INSERT INTO products (name, unit_price, stock_quantity, barcode, is_active) VALUES ($1, $2, $3, $4, $5) RETURNING id",
            name, unitPrice, stockQuantity, NewBarcode(), isActive))!;
    }

    // Cash sale inserted directly, for dates and prices the API cannot set. The total is the sum of quantity × price of its items.
    public async Task<Guid> CreateSaleAsync(Guid cashShiftId, int userId, DateTimeOffset? createdAt, params (int ProductId, int Quantity, decimal Price)[] items)
    {
        var total = items.Sum(item => item.Quantity * item.Price);
        var saleId = (Guid)(await ScalarAsync(
            "INSERT INTO sales (user_id, sale_number, payment_method, total_amount, amount_received, change_given, created_at, cash_shift_id) " +
            "VALUES ($1, $2, 0, $3, $3, 0, $4, $5) RETURNING id",
            userId, "t" + Guid.NewGuid().ToString("N")[..20], total, createdAt ?? DateTimeOffset.UtcNow, cashShiftId))!;

        foreach (var item in items)
        {
            await ExecuteAsync("INSERT INTO sale_items (sale_id, product_id, quantity, price) VALUES ($1, $2, $3, $4)",
                saleId, item.ProductId, item.Quantity, item.Price);
        }

        return saleId;
    }

    public async Task<object?> ScalarAsync(string sql, params object[] args)
    {
        await using var command = Command(sql, args);
        return await command.ExecuteScalarAsync();
    }

    public async Task ExecuteAsync(string sql, params object[] args)
    {
        await using var command = Command(sql, args);
        await command.ExecuteNonQueryAsync();
    }

    // Removes only what this instance created.
    public async Task CleanUpAsync()
    {
        // Count items reference movements, products and users, so they go before all of them
        await ExecuteAsync(
            "DELETE FROM stock_count_items WHERE product_id IN (SELECT id FROM products WHERE barcode = ANY($1)) " +
            "OR stock_count_id IN (SELECT c.id FROM stock_counts c JOIN users u ON u.id = c.user_id WHERE u.username = ANY($2))",
            _barcodes.ToArray(), _usernames.ToArray());
        await ExecuteAsync(
            "DELETE FROM stock_counts WHERE user_id IN (SELECT id FROM users WHERE username = ANY($1))", (object)_usernames.ToArray());

        // Movements reference products and users, so they go before them
        await ExecuteAsync(
            "DELETE FROM stock_movements WHERE product_id IN (SELECT id FROM products WHERE barcode = ANY($1)) " +
            "OR user_id IN (SELECT id FROM users WHERE username = ANY($2))",
            _barcodes.ToArray(), _usernames.ToArray());

        // Sales and closings reference shifts, products and users; shifts reference users
        const string testUsers = "SELECT id FROM users WHERE username = ANY($1)";
        const string testShifts = $"SELECT id FROM cash_shifts WHERE opened_by_user_id IN ({testUsers})";
        const string testSales = $"SELECT id FROM sales WHERE user_id IN ({testUsers}) OR cash_shift_id IN ({testShifts})";
        // Typed as object so params takes the array as one parameter instead of spreading it
        object usernames = _usernames.ToArray();
        await ExecuteAsync($"DELETE FROM sale_items WHERE sale_id IN ({testSales})", usernames);
        await ExecuteAsync($"DELETE FROM sales WHERE id IN ({testSales})", usernames);
        await ExecuteAsync($"DELETE FROM cash_closings WHERE user_id IN ({testUsers}) OR cash_shift_id IN ({testShifts})", usernames);
        await ExecuteAsync($"DELETE FROM cash_shifts WHERE id IN ({testShifts})", usernames);

        foreach (var username in _usernames)
        {
            await ExecuteAsync("DELETE FROM report_schedules WHERE user_id IN (SELECT id FROM users WHERE username = $1)", username);
            await ExecuteAsync("DELETE FROM push_subscriptions WHERE user_id IN (SELECT id FROM users WHERE username = $1)", username);
            await ExecuteAsync("DELETE FROM user_sessions WHERE user_id IN (SELECT id FROM users WHERE username = $1)", username);
            await ExecuteAsync("DELETE FROM users WHERE username = $1", username);
        }

        foreach (var barcode in _barcodes)
        {
            await ExecuteAsync("DELETE FROM products WHERE barcode = $1", barcode);
        }
    }

    private NpgsqlCommand Command(string sql, object[] args)
    {
        var command = dataSource.CreateCommand(sql);
        foreach (var arg in args)
        {
            command.Parameters.Add(new NpgsqlParameter { Value = arg });
        }

        return command;
    }
}
