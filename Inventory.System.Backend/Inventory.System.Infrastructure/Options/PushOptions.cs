namespace Inventory.System.Infrastructure.Options;

// VAPID keys (base64url) that identify this server to the browsers' push services. All empty turns push off.
public class PushOptions
{
    public const string SectionName = "Push";

    // mailto: or https: contact the push services can use, e.g. "mailto:admin@example.com"
    public string Subject { get; set; } = string.Empty;
    public string PublicKey { get; set; } = string.Empty;
    public string PrivateKey { get; set; } = string.Empty;

    public bool IsConfigured => PublicKey.Length > 0 && PrivateKey.Length > 0 && Subject.Length > 0;
    public bool IsEmpty => PublicKey.Length == 0 && PrivateKey.Length == 0 && Subject.Length == 0;
}
