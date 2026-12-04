namespace Inventory.System.Infrastructure.Persistence.Helpers;

public static class SqlHelper
{
    // ILIKE treats % and _ as wildcards; escape them so a search for "%" matches the literal character.
    // Returns null for a blank search so the SQL function skips the filter.
    public static string? EscapeLike(string? search) =>
        string.IsNullOrWhiteSpace(search)
            ? null
            : search.Trim().Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
