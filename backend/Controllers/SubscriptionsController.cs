using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteSync.API.Auth;
using SiteSync.API.Authorization;
using SiteSync.API.Common;
using SiteSync.API.DTOs.Subscriptions;
using SiteSync.API.Services;

namespace SiteSync.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SubscriptionsController : ControllerBase
{
    private readonly ISubscriptionService _subscriptionService;
    private readonly ICurrentUserService _currentUser;

    public SubscriptionsController(ISubscriptionService subscriptionService, ICurrentUserService currentUser)
    {
        _subscriptionService = subscriptionService;
        _currentUser = currentUser;
    }

    // ── Plan Endpoints (publicly accessible by all authenticated users for listing) ──

    [HttpGet("plans")]
    public async Task<IActionResult> GetPlans([FromQuery] bool includeInactive = false)
    {
        // Non-super-admins only see active plans
        if (!_currentUser.IsSuperAdmin) includeInactive = false;
        var plans = await _subscriptionService.GetAllPlansAsync(includeInactive);
        return Ok(ApiResponse<IEnumerable<SubscriptionPlanResponseDto>>.Ok(plans));
    }

    [HttpGet("plans/{id:int}")]
    public async Task<IActionResult> GetPlan(int id)
    {
        var plan = await _subscriptionService.GetPlanByIdAsync(id);
        return Ok(ApiResponse<SubscriptionPlanResponseDto>.Ok(plan));
    }

    [HttpPost("plans")]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> CreatePlan([FromBody] CreateSubscriptionPlanDto dto)
    {
        var plan = await _subscriptionService.CreatePlanAsync(dto, _currentUser);
        return StatusCode(201, ApiResponse<SubscriptionPlanResponseDto>.Ok(plan, "Plan created successfully"));
    }

    [HttpPut("plans/{id:int}")]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> UpdatePlan(int id, [FromBody] UpdateSubscriptionPlanDto dto)
    {
        await _subscriptionService.UpdatePlanAsync(id, dto, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Plan updated successfully"));
    }

    [HttpDelete("plans/{id:int}")]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> DeletePlan(int id)
    {
        await _subscriptionService.DeletePlanAsync(id, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Subscription plan deleted successfully"));
    }

    [HttpPatch("plans/{id:int}/toggle-publish")]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> TogglePlanPublish(int id)
    {
        var isNowActive = await _subscriptionService.TogglePlanPublishAsync(id, _currentUser);
        var statusMsg = isNowActive ? "Plan published successfully" : "Plan unpublished (hidden from customers)";
        return Ok(ApiResponse<bool>.Ok(isNowActive, statusMsg));
    }

    // ── Platform Feature Registry Endpoints ────────────────

    [HttpGet("features")]
    public async Task<IActionResult> GetFeatures()
    {
        var features = await _subscriptionService.GetAllFeaturesAsync();
        return Ok(ApiResponse<IEnumerable<SubscriptionFeatureDto>>.Ok(features));
    }

    [HttpGet("features/{id:int}")]
    public async Task<IActionResult> GetFeatureById(int id)
    {
        var feature = await _subscriptionService.GetFeatureByIdAsync(id);
        return Ok(ApiResponse<SubscriptionFeatureDto>.Ok(feature));
    }

    [HttpPost("features")]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> CreateFeature([FromBody] CreateSubscriptionFeatureDto dto)
    {
        var feature = await _subscriptionService.CreateFeatureAsync(dto, _currentUser);
        return StatusCode(201, ApiResponse<SubscriptionFeatureDto>.Ok(feature, "Feature created successfully"));
    }

    [HttpPut("features/{id:int}")]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> UpdateFeature(int id, [FromBody] UpdateSubscriptionFeatureDto dto)
    {
        await _subscriptionService.UpdateFeatureAsync(id, dto, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Feature updated successfully"));
    }

    [HttpDelete("features/{id:int}")]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> DeleteFeature(int id)
    {
        await _subscriptionService.DeleteFeatureAsync(id, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Feature deleted successfully"));
    }

    // ── Admin's Own Subscription ───────────────────────────

    [HttpGet("mine")]
    public async Task<IActionResult> GetMySubscription()
    {
        if (_currentUser.IsSuperAdmin)
            return Ok(ApiResponse<SubscriptionResponseDto?>.Ok(null, "Super Admin has universal platform oversight without an organization subscription."));

        var orgId = _currentUser.OrgId ?? throw new BadRequestException("User has no organization context");
        var sub = await _subscriptionService.GetMySubscriptionAsync(orgId);
        return Ok(ApiResponse<SubscriptionResponseDto>.Ok(sub));
    }

    [HttpGet("mine/usage")]
    public async Task<IActionResult> GetMyUsage()
    {
        if (_currentUser.IsSuperAdmin)
            return Ok(ApiResponse<SubscriptionUsageDto?>.Ok(null, "Super Admin has universal platform access."));

        var orgId = _currentUser.OrgId ?? throw new BadRequestException("User has no organization context");
        var usage = await _subscriptionService.GetOrgUsageWithLimitsAsync(orgId);
        return Ok(ApiResponse<SubscriptionUsageDto>.Ok(usage));
    }

    [HttpPost("storage/recalculate")]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    public async Task<IActionResult> RecalculateStorage([FromQuery] int? orgId)
    {
        var targetOrgId = _currentUser.IsSuperAdmin && orgId.HasValue ? orgId.Value : (_currentUser.OrgId ?? 0);
        if (targetOrgId == 0) throw new BadRequestException("Organization context is missing.");
        var usage = await _subscriptionService.RecalculateStorageUsageAsync(targetOrgId, _currentUser);
        return Ok(ApiResponse<SubscriptionUsageDto>.Ok(usage, "Storage quota usage recalculated successfully"));
    }

    [HttpGet("mine/history")]
    [Authorize(Policy = Policies.AdminOrAbove)]
    public async Task<IActionResult> GetMyBillingHistory()
    {
        if (_currentUser.IsSuperAdmin)
            return Ok(ApiResponse<IEnumerable<BillingInvoiceDto>>.Ok(Array.Empty<BillingInvoiceDto>()));

        var orgId = _currentUser.OrgId ?? throw new BadRequestException("User has no organization context");
        var history = await _subscriptionService.GetBillingHistoryAsync(orgId);
        return Ok(ApiResponse<IEnumerable<BillingInvoiceDto>>.Ok(history));
    }

    [HttpGet("mine/subscription-history")]
    [Authorize(Policy = Policies.AdminOrAbove)]
    public async Task<IActionResult> GetMySubscriptionHistory()
    {
        if (_currentUser.IsSuperAdmin)
            return Ok(ApiResponse<IEnumerable<SubscriptionResponseDto>>.Ok(Array.Empty<SubscriptionResponseDto>()));

        var orgId = _currentUser.OrgId ?? throw new BadRequestException("User has no organization context");
        var history = await _subscriptionService.GetSubscriptionHistoryAsync(orgId);
        return Ok(ApiResponse<IEnumerable<SubscriptionResponseDto>>.Ok(history));
    }

    /// <summary>Contractor Admin subscribes or upgrades company plan</summary>
    [HttpPost("mine/subscribe")]
    [Authorize(Policy = Policies.AdminOrAbove)]
    public async Task<IActionResult> SubscribeMyPlan([FromBody] SubscribePlanDto dto)
    {
        var result = await _subscriptionService.SubscribeToPlanAsync(dto, _currentUser);
        return Ok(ApiResponse<SubscriptionResponseDto>.Ok(result, "Subscribed to plan successfully"));
    }

    /// <summary>Contractor Admin schedules downgrade to take effect at end of current billing cycle without immediate charge</summary>
    [HttpPost("mine/schedule-downgrade")]
    [Authorize(Policy = Policies.AdminOrAbove)]
    public async Task<IActionResult> ScheduleDowngrade([FromBody] ScheduleDowngradeDto dto)
    {
        var result = await _subscriptionService.ScheduleDowngradeAsync(dto, _currentUser);
        return Ok(ApiResponse<SubscriptionResponseDto>.Ok(result, "Downgrade scheduled successfully for end of current billing cycle"));
    }

    /// <summary>Contractor Admin cancels a pending scheduled downgrade</summary>
    [HttpPost("mine/cancel-downgrade")]
    [Authorize(Policy = Policies.AdminOrAbove)]
    public async Task<IActionResult> CancelScheduledDowngrade()
    {
        var result = await _subscriptionService.CancelScheduledDowngradeAsync(_currentUser);
        return Ok(ApiResponse<SubscriptionResponseDto>.Ok(result, "Scheduled downgrade cancelled successfully"));
    }

    // ── Razorpay Integration Endpoints ─────────────────────

    /// <summary>
    /// Company Owner starts a Razorpay subscription checkout session
    /// </summary>
    [HttpPost("checkout")]
    [Authorize(Policy = Policies.AdminOrAbove)]
    public async Task<IActionResult> CreateCheckoutSession([FromBody] CreateCheckoutSessionDto dto)
    {
        var session = await _subscriptionService.CreateCheckoutSessionAsync(dto, _currentUser);
        return Ok(ApiResponse<CheckoutSessionResponseDto>.Ok(session, "Checkout session initialized successfully"));
    }

    /// <summary>
    /// Company Owner submits payment signature for backend verification and authoritative subscription activation
    /// </summary>
    [HttpPost("verify-payment")]
    [Authorize(Policy = Policies.AdminOrAbove)]
    public async Task<IActionResult> VerifyPayment([FromBody] VerifyPaymentDto dto)
    {
        var activated = await _subscriptionService.VerifyPaymentAsync(dto, _currentUser);
        return Ok(ApiResponse<SubscriptionResponseDto>.Ok(activated, "Subscription payment verified and activated successfully"));
    }

    /// <summary>
    /// Company Owner views their company's payment transaction history
    /// </summary>
    [HttpGet("payments/mine")]
    [Authorize(Policy = Policies.AdminOrAbove)]
    public async Task<IActionResult> GetMyPayments()
    {
        if (_currentUser.IsSuperAdmin)
            return Ok(ApiResponse<IEnumerable<SubscriptionPaymentResponseDto>>.Ok(Array.Empty<SubscriptionPaymentResponseDto>()));

        var orgId = _currentUser.OrgId ?? throw new BadRequestException("User has no organization context");
        var payments = await _subscriptionService.GetMyPaymentsAsync(orgId);
        return Ok(ApiResponse<IEnumerable<SubscriptionPaymentResponseDto>>.Ok(payments));
    }

    /// <summary>
    /// Super Admin views platform-wide payment transaction history
    /// </summary>
    [HttpGet("payments/all")]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> GetAllPayments()
    {
        var payments = await _subscriptionService.GetAllPaymentsAsync();
        return Ok(ApiResponse<IEnumerable<SubscriptionPaymentResponseDto>>.Ok(payments));
    }

    /// <summary>
    /// Super Admin explicitly synchronizes a plan with Razorpay
    /// </summary>
    [HttpPost("plans/{id:int}/sync-razorpay")]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> SyncPlanRazorpay(int id)
    {
        var result = await _subscriptionService.SyncPlanWithRazorpayAsync(id, _currentUser);
        return Ok(ApiResponse<SyncPlanRazorpayDto>.Ok(result, result.Message));
    }

    // ── Super Admin: Platform-Wide Endpoints ───────────────

    [HttpGet]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> GetAllSubscriptions()
    {
        var subs = await _subscriptionService.GetAllSubscriptionsAsync();
        return Ok(ApiResponse<IEnumerable<SubscriptionResponseDto>>.Ok(subs));
    }

    [HttpGet("all-details")]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> GetAllSubscriptionsWithDetails(
        [FromQuery] string? search,
        [FromQuery] string? status)
    {
        var subs = await _subscriptionService.GetAllSubscriptionsWithDetailsAsync(search, status);
        return Ok(ApiResponse<IEnumerable<SubscriptionDetailDto>>.Ok(subs));
    }

    [HttpGet("analytics")]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> GetPlatformAnalytics()
    {
        var analytics = await _subscriptionService.GetPlatformAnalyticsAsync();
        return Ok(ApiResponse<PlatformAnalyticsDto>.Ok(analytics));
    }

    [HttpGet("org/{orgId:int}/history")]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> GetOrgSubscriptionHistory(int orgId)
    {
        var history = await _subscriptionService.GetSubscriptionHistoryAsync(orgId);
        return Ok(ApiResponse<IEnumerable<SubscriptionResponseDto>>.Ok(history));
    }

    [HttpGet("org/{orgId:int}/billing")]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> GetOrgBillingHistory(int orgId)
    {
        var history = await _subscriptionService.GetBillingHistoryAsync(orgId);
        return Ok(ApiResponse<IEnumerable<BillingInvoiceDto>>.Ok(history));
    }

    [HttpGet("org/{orgId:int}/usage")]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> GetOrgUsage(int orgId)
    {
        var usage = await _subscriptionService.GetOrgUsageWithLimitsAsync(orgId);
        return Ok(ApiResponse<SubscriptionUsageDto>.Ok(usage));
    }

    // ── Super Admin: Management Actions ───────────────────

    /// <summary>Legacy assign endpoint — still supported for backward compatibility</summary>
    [HttpPost("assign")]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> AssignSubscription([FromBody] AssignSubscriptionDto dto)
    {
        var id = await _subscriptionService.AssignSubscriptionAsync(dto);
        return StatusCode(201, ApiResponse<int>.Ok(id, "Subscription assigned successfully"));
    }

    /// <summary>Full subscription change with billing record and audit trail</summary>
    [HttpPost("admin/change")]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> AdminChangeSubscription([FromBody] AdminChangeSubscriptionDto dto)
    {
        await _subscriptionService.AdminChangeSubscriptionAsync(dto, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Subscription changed successfully"));
    }

    [HttpPost("admin/suspend")]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> AdminSuspend([FromBody] AdminSuspendDto dto)
    {
        await _subscriptionService.AdminSuspendSubscriptionAsync(dto, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Subscription suspended"));
    }

    [HttpPost("admin/reactivate")]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> AdminReactivate([FromBody] AdminReactivateDto dto)
    {
        await _subscriptionService.AdminReactivateSubscriptionAsync(dto, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Subscription reactivated"));
    }
}
