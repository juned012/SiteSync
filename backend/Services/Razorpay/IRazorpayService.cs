using SiteSync.API.Models;

namespace SiteSync.API.Services.Razorpay;

public interface IRazorpayService
{
    bool IsConfigured { get; }
    string KeyId { get; }

    /// <summary>
    /// Obtains existing or creates a new Razorpay Plan ID for the given subscription plan and billing cycle.
    /// </summary>
    Task<string> GetOrCreatePlanAsync(SubscriptionPlan plan, string billingCycle);

    /// <summary>
    /// Creates a recurring Razorpay Subscription for the company workspace.
    /// </summary>
    Task<string> CreateSubscriptionAsync(SubscriptionPlan plan, string billingCycle, Organization org, User customerUser);

    /// <summary>
    /// Creates a one-time Razorpay Order (used for immediate or non-mandate payments).
    /// </summary>
    Task<string> CreateOrderAsync(decimal amount, string currency, string receipt, Dictionary<string, string>? notes = null);

    /// <summary>
    /// Verifies the Razorpay checkout callback signature for recurring subscription checkout:
    /// HMAC-SHA256(razorpay_payment_id + "|" + razorpay_subscription_id, KeySecret)
    /// </summary>
    bool VerifySubscriptionPaymentSignature(string paymentId, string subscriptionId, string signature);

    /// <summary>
    /// Verifies the Razorpay checkout callback signature for order checkout:
    /// HMAC-SHA256(razorpay_order_id + "|" + razorpay_payment_id, KeySecret)
    /// </summary>
    bool VerifyOrderPaymentSignature(string orderId, string paymentId, string signature);

    /// <summary>
    /// Verifies incoming Razorpay webhook signature:
    /// HMAC-SHA256(rawBody, WebhookSecret) against X-Razorpay-Signature header
    /// </summary>
    bool VerifyWebhookSignature(string rawBody, string signatureHeader);

    /// <summary>
    /// Cancels a subscription in Razorpay.
    /// </summary>
    Task<bool> CancelSubscriptionAsync(string razorpaySubscriptionId, bool cancelAtCycleEnd = true);
}
