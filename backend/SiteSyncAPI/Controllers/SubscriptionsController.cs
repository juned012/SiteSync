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

    [HttpGet("plans")]
    public async Task<IActionResult> GetPlans([FromQuery] bool includeInactive = false)
    {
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
        var plan = await _subscriptionService.CreatePlanAsync(dto);
        return StatusCode(201, ApiResponse<SubscriptionPlanResponseDto>.Ok(plan, "Plan created"));
    }

    [HttpPut("plans/{id:int}")]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> UpdatePlan(int id, [FromBody] UpdateSubscriptionPlanDto dto)
    {
        await _subscriptionService.UpdatePlanAsync(id, dto);
        return Ok(ApiResponse<string>.Ok("", "Plan updated"));
    }

    [HttpGet]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> GetAllSubscriptions()
    {
        var subs = await _subscriptionService.GetAllSubscriptionsAsync();
        return Ok(ApiResponse<IEnumerable<SubscriptionResponseDto>>.Ok(subs));
    }

    [HttpGet("mine")]
    public async Task<IActionResult> GetMySubscription()
    {
        var orgId = _currentUser.OrgId ?? throw new BadRequestException("User has no organization context");
        var sub = await _subscriptionService.GetMySubscriptionAsync(orgId);
        return Ok(ApiResponse<SubscriptionResponseDto>.Ok(sub));
    }

    [HttpPost("assign")]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> AssignSubscription([FromBody] AssignSubscriptionDto dto)
    {
        var id = await _subscriptionService.AssignSubscriptionAsync(dto);
        return StatusCode(201, ApiResponse<int>.Ok(id, "Subscription assigned"));
    }
}
