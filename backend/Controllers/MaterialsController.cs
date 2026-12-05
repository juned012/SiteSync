using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteSync.API.Auth;
using SiteSync.API.Authorization;
using SiteSync.API.Common;
using SiteSync.API.DTOs.Materials;
using SiteSync.API.Services;

namespace SiteSync.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[RequireFeature("materials")]
public class MaterialsController : ControllerBase
{
    private readonly IMaterialService _materialService;
    private readonly ICurrentUserService _currentUser;

    public MaterialsController(IMaterialService materialService, ICurrentUserService currentUser)
    {
        _materialService = materialService; _currentUser = currentUser;
    }

    // ── MATERIALS CRUD ──────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] MaterialFilterDto filter)
    {
        var (items, total) = await _materialService.GetAllAsync(filter, _currentUser);
        return Ok(PagedResponse<MaterialResponseDto>.Create(items, total, filter.Page, filter.PageSize));
    }

    [HttpGet("low-stock")]
    [Authorize(Policy = Policies.SupervisorOrAbove)]
    public async Task<IActionResult> GetLowStock()
    {
        var items = await _materialService.GetLowStockAsync(_currentUser);
        return Ok(ApiResponse<IEnumerable<MaterialResponseDto>>.Ok(items));
    }

    [HttpGet("movements")]
    public async Task<IActionResult> GetAllMovements()
    {
        var movements = await _materialService.GetAllMovementsAsync(_currentUser);
        return Ok(ApiResponse<IEnumerable<StockMovementResponseDto>>.Ok(movements));
    }

    [HttpGet("next-code")]
    public async Task<IActionResult> GetNextCode()
    {
        var code = await _materialService.GetNextMaterialCodeAsync(_currentUser);
        return Ok(ApiResponse<string>.Ok(code, "Next material code generated"));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var material = await _materialService.GetByIdAsync(id, _currentUser);
        return Ok(ApiResponse<MaterialResponseDto>.Ok(material));
    }

    [HttpPost]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    public async Task<IActionResult> Create([FromBody] CreateMaterialDto dto)
    {
        var material = await _materialService.CreateAsync(dto, _currentUser);
        return StatusCode(201, ApiResponse<MaterialResponseDto>.Ok(material, "Material added"));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateMaterialDto dto)
    {
        await _materialService.UpdateAsync(id, dto, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Material updated"));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.AdminOrAbove)]
    public async Task<IActionResult> Delete(int id)
    {
        await _materialService.DeleteAsync(id, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Material deleted"));
    }

    // ── STOCK MOVEMENTS ─────────────────────────────────────

    [HttpGet("{id:int}/movements")]
    public async Task<IActionResult> GetMovements(int id)
    {
        var movements = await _materialService.GetMovementsAsync(id, _currentUser);
        return Ok(ApiResponse<IEnumerable<StockMovementResponseDto>>.Ok(movements));
    }

    [HttpPost("stock-movement")]
    [Authorize(Policy = Policies.SupervisorOrAbove)]
    public async Task<IActionResult> RecordMovement([FromBody] StockMovementDto dto)
    {
        await _materialService.RecordMovementAsync(dto, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Stock movement recorded"));
    }

    // ── MATERIAL REQUESTS ───────────────────────────────────

    [HttpGet("requests")]
    public async Task<IActionResult> GetRequests([FromQuery] MaterialRequestFilterDto filter)
    {
        var (items, total) = await _materialService.GetRequestsAsync(filter, _currentUser);
        return Ok(PagedResponse<MaterialRequestResponseDto>.Create(items, total, filter.Page, filter.PageSize));
    }

    [HttpGet("requests/{id:int}")]
    public async Task<IActionResult> GetRequestById(int id)
    {
        var request = await _materialService.GetRequestByIdAsync(id, _currentUser);
        return Ok(ApiResponse<MaterialRequestResponseDto>.Ok(request));
    }

    [HttpPost("requests")]
    [Authorize(Policy = Policies.SupervisorOrAbove)]
    public async Task<IActionResult> CreateRequest([FromBody] CreateMaterialRequestDto dto)
    {
        var request = await _materialService.CreateRequestAsync(dto, _currentUser);
        return StatusCode(201, ApiResponse<MaterialRequestResponseDto>.Ok(request, "Request submitted"));
    }

    [HttpPut("requests/{id:int}")]
    [Authorize(Policy = Policies.SupervisorOrAbove)]
    public async Task<IActionResult> UpdateRequest(int id, [FromBody] UpdateMaterialRequestDto dto)
    {
        var request = await _materialService.UpdateRequestAsync(id, dto, _currentUser);
        return Ok(ApiResponse<MaterialRequestResponseDto>.Ok(request, "Request updated"));
    }

    [HttpDelete("requests/{id:int}")]
    [Authorize(Policy = Policies.SupervisorOrAbove)]
    public async Task<IActionResult> DeleteRequest(int id)
    {
        await _materialService.DeleteRequestAsync(id, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Request deleted"));
    }

    [HttpPatch("requests/{id:int}/review")]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    public async Task<IActionResult> ReviewRequest(int id, [FromBody] ReviewMaterialRequestDto dto)
    {
        await _materialService.ReviewRequestAsync(id, dto, _currentUser);
        return Ok(ApiResponse<string>.Ok("", $"Request {dto.Status.ToLower()}"));
    }
}
