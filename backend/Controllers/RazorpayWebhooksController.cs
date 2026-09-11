using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteSync.API.Services;

namespace SiteSync.API.Controllers;

[ApiController]
[Route("api/webhooks")]
[AllowAnonymous]
public class RazorpayWebhooksController : ControllerBase
{
    private readonly ISubscriptionService _subscriptionService;
    private readonly ILogger<RazorpayWebhooksController> _logger;

    public RazorpayWebhooksController(
        ISubscriptionService subscriptionService,
        ILogger<RazorpayWebhooksController> logger)
    {
        _subscriptionService = subscriptionService;
        _logger = logger;
    }

    /// <summary>
    /// Receives authoritative webhook lifecycle events directly from Razorpay.
    /// Validates raw request payload HMAC-SHA256 signature and processes state transitions idempotently.
    /// </summary>
    [HttpPost("razorpay")]
    public async Task<IActionResult> HandleRazorpayWebhook()
    {
        if (!Request.Headers.TryGetValue("X-Razorpay-Signature", out var signatureValues))
        {
            _logger.LogWarning("Razorpay webhook rejected: missing X-Razorpay-Signature header.");
            return BadRequest(new { error = "Missing X-Razorpay-Signature header." });
        }

        var signature = signatureValues.ToString();

        // Must read raw body stream directly to preserve exact byte sequence for cryptographic signature verification
        using var reader = new StreamReader(Request.Body, Encoding.UTF8);
        var rawBody = await reader.ReadToEndAsync();

        if (string.IsNullOrWhiteSpace(rawBody))
        {
            _logger.LogWarning("Razorpay webhook rejected: request body is empty.");
            return BadRequest(new { error = "Empty webhook payload." });
        }

        var processed = await _subscriptionService.ProcessWebhookEventAsync(rawBody, signature);

        if (!processed)
        {
            _logger.LogWarning("Razorpay webhook processing returned failure (invalid signature or unprocessable event).");
            return BadRequest(new { error = "Webhook signature verification or processing failed." });
        }

        return Ok(new { status = "success" });
    }
}
