using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteSync.API.Auth;
using SiteSync.API.Authorization;
using SiteSync.API.Common;
using SiteSync.API.DTOs.Organizations;
using SiteSync.API.Services;

namespace SiteSync.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrganizationsController : ControllerBase
{
    private readonly IOrganizationService _orgService;
    private readonly ICurrentUserService _currentUser;

    public OrganizationsController(IOrganizationService orgService, ICurrentUserService currentUser)
    {
        _orgService = orgService; _currentUser = currentUser;
    }

    [HttpGet]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> GetAll([FromQuery] OrganizationFilterDto filter)
    {
        var (items, total) = await _orgService.GetAllAsync(filter);
        return Ok(PagedResponse<OrganizationResponseDto>.Create(items, total, filter.Page, filter.PageSize));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var org = await _orgService.GetByIdAsync(id, _currentUser);
        return Ok(ApiResponse<OrganizationResponseDto>.Ok(org));
    }

    [HttpGet("mine")]
    [Authorize(Policy = Policies.AdminOrAbove)]
    public async Task<IActionResult> GetMyOrg()
    {
        if (_currentUser.IsSuperAdmin)
            return Ok(ApiResponse<OrganizationResponseDto?>.Ok(null, "Super Admin is a platform administrator without an assigned contractor organization."));

        var org = await _orgService.GetMyOrgAsync(_currentUser);
        return Ok(ApiResponse<OrganizationResponseDto>.Ok(org));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.AdminOrAbove)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateOrganizationDto dto)
    {
        await _orgService.UpdateAsync(id, dto, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Organization updated successfully"));
    }

    [HttpPut("mine")]
    [Authorize(Policy = Policies.AdminOrAbove)]
    public async Task<IActionResult> UpdateMine([FromBody] UpdateOrganizationDto dto)
    {
        var orgId = _currentUser.OrgId ?? throw new BadRequestException("User has no organization context");
        await _orgService.UpdateAsync(orgId, dto, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Organization updated successfully"));
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> ChangeStatus(int id, [FromBody] OrgStatusDto dto)
    {
        await _orgService.ChangeStatusAsync(id, dto.Status, _currentUser);
        return Ok(ApiResponse<string>.Ok("", $"Organization status changed to {dto.Status}"));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.SuperAdminOnly)]
    public async Task<IActionResult> Delete(int id)
    {
        await _orgService.DeleteAsync(id, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Organization deleted successfully"));
    }
}
