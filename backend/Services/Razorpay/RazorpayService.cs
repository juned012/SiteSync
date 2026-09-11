using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using SiteSync.API.Common;
using SiteSync.API.Models;

namespace SiteSync.API.Services.Razorpay;

public class RazorpayService : IRazorpayService
{
    private readonly HttpClient _httpClient;
    private readonly RazorpayOptions _options;
    private readonly ILogger<RazorpayService> _logger;

    public RazorpayService(
        HttpClient httpClient,
        IOptions<RazorpayOptions> options,
        ILogger<RazorpayService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;

        _httpClient.BaseAddress = new Uri("https://api.razorpay.com/v1/");
        _httpClient.Timeout = TimeSpan.FromSeconds(30);

        if (_options.IsConfigured)
        {
            var authBytes = Encoding.ASCII.GetBytes($"{_options.KeyId}:{_options.KeySecret}");
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Basic", Convert.ToBase64String(authBytes));
        }
        else
        {
            _logger.LogWarning("⚠️ Razorpay credentials are not fully configured. Subscriptions will run in offline simulation mode until KeyId and KeySecret are set.");
        }
    }

    public bool IsConfigured => _options.IsConfigured;
    public string KeyId => _options.KeyId;

    public async Task<string> GetOrCreatePlanAsync(SubscriptionPlan plan, string billingCycle)
    {
        var isYearly = string.Equals(billingCycle, "YEARLY", StringComparison.OrdinalIgnoreCase);
        var existingPlanId = isYearly ? plan.RazorpayPlanIdYearly : plan.RazorpayPlanIdMonthly;

        if (!string.IsNullOrWhiteSpace(existingPlanId) && (!IsConfigured || !existingPlanId.StartsWith("plan_test_")))
        {
            return existingPlanId;
        }

        if (!IsConfigured)
        {
            var mockPlanId = $"plan_test_{plan.Id}_{billingCycle.ToLowerInvariant()}_{DateTime.UtcNow.Ticks.ToString()[^6..]}";
            _logger.LogInformation("Razorpay not configured; returning mock plan ID: {PlanId}", mockPlanId);
            return mockPlanId;
        }

        // Amount in currency subunits (paise for INR)
        var price = isYearly ? plan.PriceYearly : plan.PriceMonthly;
        var amountSubunits = (long)(price * 100);
        var period = isYearly ? "yearly" : "monthly";

        var payload = new
        {
            period = period,
            interval = 1,
            item = new
            {
                name = $"{plan.DisplayName} ({billingCycle})",
                amount = amountSubunits,
                currency = plan.Currency ?? "INR",
                description = $"{plan.DisplayName} - {billingCycle} subscription on SiteSync"
            }
        };

        var response = await _httpClient.PostAsync("plans", JsonContent(payload));
        var responseContent = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Failed to create Razorpay plan for {PlanName} ({Cycle}): Status {Status}, Response: {Response}",
                plan.DisplayName, billingCycle, response.StatusCode, responseContent);
            throw new BadRequestException($"Razorpay Plan creation failed: {ExtractErrorMessage(responseContent)}");
        }

        var json = JsonNode.Parse(responseContent);
        var razorpayPlanId = json?["id"]?.ToString()
            ?? throw new InvalidOperationException("Razorpay returned invalid plan payload without 'id'.");

        _logger.LogInformation("✅ Created Razorpay plan {RazorpayPlanId} for {PlanName} ({Cycle})",
            razorpayPlanId, plan.DisplayName, billingCycle);

        return razorpayPlanId;
    }

    public async Task<string> CreateSubscriptionAsync(
        SubscriptionPlan plan,
        string billingCycle,
        Organization org,
        User customerUser)
    {
        var isYearly = string.Equals(billingCycle, "YEARLY", StringComparison.OrdinalIgnoreCase);
        var razorpayPlanId = await GetOrCreatePlanAsync(plan, billingCycle);

        if (!IsConfigured)
        {
            var mockSubId = $"sub_test_{org.Id}_{DateTime.UtcNow.Ticks.ToString()[^8..]}";
            _logger.LogInformation("Razorpay not configured; returning mock subscription ID: {SubId}", mockSubId);
            return mockSubId;
        }

        // Monthly = 60 cycles (5 years), Yearly = 10 cycles (10 years)
        var totalCount = isYearly ? 10 : 60;

        var payload = new
        {
            plan_id = razorpayPlanId,
            total_count = totalCount,
            quantity = 1,
            customer_notify = 1,
            notes = new Dictionary<string, string>
            {
                ["orgId"] = org.Id.ToString(),
                ["orgName"] = org.Name,
                ["planId"] = plan.Id.ToString(),
                ["planName"] = plan.DisplayName,
                ["userId"] = customerUser.Id.ToString(),
                ["billingCycle"] = billingCycle.ToUpperInvariant()
            }
        };

        var response = await _httpClient.PostAsync("subscriptions", JsonContent(payload));
        var responseContent = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Failed to create Razorpay subscription for Org #{OrgId}, Plan {PlanId}: Status {Status}, Response: {Response}",
                org.Id, plan.Id, response.StatusCode, responseContent);
            throw new BadRequestException($"Razorpay Subscription creation failed: {ExtractErrorMessage(responseContent)}");
        }

        var json = JsonNode.Parse(responseContent);
        var razorpaySubId = json?["id"]?.ToString()
            ?? throw new InvalidOperationException("Razorpay returned invalid subscription payload without 'id'.");

        _logger.LogInformation("✅ Created Razorpay subscription {RazorpaySubId} for Org #{OrgId} on Plan {PlanId}",
            razorpaySubId, org.Id, plan.Id);

        return razorpaySubId;
    }

    public async Task<string> CreateOrderAsync(decimal amount, string currency, string receipt, Dictionary<string, string>? notes = null)
    {
        if (!IsConfigured)
        {
            return $"order_test_{DateTime.UtcNow.Ticks.ToString()[^8..]}";
        }

        var amountSubunits = (long)(amount * 100);
        var payload = new
        {
            amount = amountSubunits,
            currency = currency,
            receipt = receipt,
            notes = notes ?? new Dictionary<string, string>()
        };

        var response = await _httpClient.PostAsync("orders", JsonContent(payload));
        var responseContent = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Failed to create Razorpay order: Status {Status}, Response: {Response}",
                response.StatusCode, responseContent);
            throw new BadRequestException($"Razorpay Order creation failed: {ExtractErrorMessage(responseContent)}");
        }

        var json = JsonNode.Parse(responseContent);
        return json?["id"]?.ToString()
            ?? throw new InvalidOperationException("Razorpay returned invalid order payload without 'id'.");
    }

    public bool VerifySubscriptionPaymentSignature(string paymentId, string subscriptionId, string signature)
    {
        if (!IsConfigured)
        {
            _logger.LogWarning("Razorpay not configured; passing signature verification in offline test mode.");
            return true;
        }

        // Razorpay Subscription verification payload: payment_id + "|" + subscription_id
        var payload = $"{paymentId}|{subscriptionId}";
        return VerifyHmacSha256(payload, _options.KeySecret, signature);
    }

    public bool VerifyOrderPaymentSignature(string orderId, string paymentId, string signature)
    {
        if (!IsConfigured)
        {
            return true;
        }

        // Razorpay Order verification payload: order_id + "|" + payment_id
        var payload = $"{orderId}|{paymentId}";
        return VerifyHmacSha256(payload, _options.KeySecret, signature);
    }

    public bool VerifyWebhookSignature(string rawBody, string signatureHeader)
    {
        if (string.IsNullOrWhiteSpace(_options.WebhookSecret))
        {
            _logger.LogWarning("Razorpay WebhookSecret is not configured. Webhook signature validation cannot proceed.");
            return false;
        }

        return VerifyHmacSha256(rawBody, _options.WebhookSecret, signatureHeader);
    }

    public async Task<bool> CancelSubscriptionAsync(string razorpaySubscriptionId, bool cancelAtCycleEnd = true)
    {
        if (!IsConfigured || razorpaySubscriptionId.StartsWith("sub_test_"))
        {
            _logger.LogInformation("Cancelled mock Razorpay subscription: {SubId}", razorpaySubscriptionId);
            return true;
        }

        var payload = new
        {
            cancel_at_cycle_end = cancelAtCycleEnd ? 1 : 0
        };

        var response = await _httpClient.PostAsync($"subscriptions/{razorpaySubscriptionId}/cancel", JsonContent(payload));
        return response.IsSuccessStatusCode;
    }

    private static bool VerifyHmacSha256(string payload, string secret, string expectedSignature)
    {
        if (string.IsNullOrWhiteSpace(payload) || string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(expectedSignature))
            return false;

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hashBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        var computedSignature = Convert.ToHexString(hashBytes).ToLowerInvariant();

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(computedSignature),
            Encoding.UTF8.GetBytes(expectedSignature.Trim().ToLowerInvariant())
        );
    }

    private static StringContent JsonContent(object obj) =>
        new(JsonSerializer.Serialize(obj), Encoding.UTF8, "application/json");

    private static string ExtractErrorMessage(string responseContent)
    {
        try
        {
            var node = JsonNode.Parse(responseContent);
            return node?["error"]?["description"]?.ToString()
                ?? node?["message"]?.ToString()
                ?? responseContent;
        }
        catch
        {
            return responseContent;
        }
    }
}
