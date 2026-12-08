using System.Security.Cryptography;
using System.Text;

namespace Inventory.System.Api.Options;

// Key that lets the daily workflow run the scheduled reports without a user session. Empty rejects every call.
public class ReportRunOptions
{
    public const string SectionName = "Reports";
    public const string HeaderName = "X-Report-Key";
    public const int MinKeyLength = 32;

    public string RunKey { get; set; } = string.Empty;

    // Hashing first gives both values the same length, so the comparison time reveals nothing about the key
    public bool Accepts(string? key) =>
        RunKey.Length > 0 && key is not null && CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(key)), SHA256.HashData(Encoding.UTF8.GetBytes(RunKey)));
}
