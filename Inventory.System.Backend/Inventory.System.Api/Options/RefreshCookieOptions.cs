namespace Inventory.System.Api.Options;

public class RefreshCookieOptions
{
    public string Name { get; set; } = string.Empty;
    public string CsrfHeaderName { get; set; } = string.Empty;
    public string[] AllowedOrigins { get; set; } = [];
    public CookieOptions Cookie { get; set; } = new();
}
