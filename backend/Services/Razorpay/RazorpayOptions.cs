namespace SiteSync.API.Services.Razorpay;

public class RazorpayOptions
{
    public const string SectionName = "Razorpay";

    /// <summary>
    /// Operating mode: "Test" or "Live"
    /// </summary>
    public string Mode { get; set; } = "Test";

    /// <summary>
    /// Razorpay Key ID (Safe to expose to frontend for Checkout)
    /// </summary>
    public string KeyId { get; set; } = string.Empty;

    /// <summary>
    /// Razorpay Key Secret (Strictly backend-only; never exposed to frontend or committed)
    /// </summary>
    public string KeySecret { get; set; } = string.Empty;

    /// <summary>
    /// Razorpay Webhook Secret for HMAC-SHA256 signature verification of webhook events
    /// </summary>
    public string WebhookSecret { get; set; } = string.Empty;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(KeyId) && !string.IsNullOrWhiteSpace(KeySecret);

    public bool IsLiveMode =>
        string.Equals(Mode, "Live", StringComparison.OrdinalIgnoreCase);
}
