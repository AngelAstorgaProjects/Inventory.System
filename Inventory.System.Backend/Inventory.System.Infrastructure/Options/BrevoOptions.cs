namespace Inventory.System.Infrastructure.Options;

// Account that sends the scheduled reports by email. All empty turns the emails off.
public class BrevoOptions
{
    public const string SectionName = "Brevo";

    public string ApiKey { get; set; } = string.Empty;
    // Must be a sender verified in Brevo
    public string SenderEmail { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;

    public bool IsConfigured => ApiKey.Length > 0 && SenderEmail.Length > 0 && SenderName.Length > 0;
    public bool IsEmpty => ApiKey.Length == 0 && SenderEmail.Length == 0 && SenderName.Length == 0;
}
