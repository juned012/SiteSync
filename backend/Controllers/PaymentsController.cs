using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteSync.API.Auth;
using SiteSync.API.Authorization;
using SiteSync.API.Common;
using SiteSync.API.DTOs.Payments;
using SiteSync.API.Services;

namespace SiteSync.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[RequireFeature("payments")]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentService _paymentService;
    private readonly ICurrentUserService _currentUser;

    public PaymentsController(IPaymentService paymentService, ICurrentUserService currentUser)
    {
        _paymentService = paymentService; _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PaymentFilterDto filter)
    {
        var (items, total) = await _paymentService.GetAllAsync(filter, _currentUser);
        return Ok(PagedResponse<PaymentResponseDto>.Create(items, total, filter.Page, filter.PageSize));
    }

    [HttpGet("wage-summary")]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    public async Task<IActionResult> GetWageSummary([FromQuery] DateTime startDate, [FromQuery] DateTime endDate, [FromQuery] int? projectId)
    {
        var summary = await _paymentService.GetWageSummaryAsync(startDate, endDate, projectId, _currentUser);
        return Ok(ApiResponse<IEnumerable<WageSummaryDto>>.Ok(summary));
    }

    [HttpGet("my-payments")]
    public async Task<IActionResult> GetMyPayments([FromQuery] PaymentFilterDto filter)
    {
        var (items, total) = await _paymentService.GetMyPaymentsAsync(filter, _currentUser);
        return Ok(PagedResponse<PaymentResponseDto>.Create(items, total, filter.Page, filter.PageSize));
    }

    [HttpPost]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    public async Task<IActionResult> Create([FromBody] CreatePaymentDto dto)
    {
        var payment = await _paymentService.CreateAsync(dto, _currentUser);
        return StatusCode(201, ApiResponse<PaymentResponseDto>.Ok(payment, "Payment recorded"));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.AdminOrAbove)]
    public async Task<IActionResult> Delete(int id)
    {
        await _paymentService.DeleteAsync(id, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Payment deleted"));
    }
}
