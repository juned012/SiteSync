using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteSync.API.Auth;
using SiteSync.API.Authorization;
using SiteSync.API.Common;
using SiteSync.API.DTOs.Documents;
using SiteSync.API.Services;

namespace SiteSync.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[RequireFeature("documents")]
public class DocumentsController : ControllerBase
{
    private readonly IDocumentService _documentService;
    private readonly ICurrentUserService _currentUser;

    public DocumentsController(IDocumentService documentService, ICurrentUserService currentUser)
    {
        _documentService = documentService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] DocumentFilterDto filter)
    {
        var (items, total) = await _documentService.GetAllAsync(filter, _currentUser);
        return Ok(PagedResponse<DocumentResponseDto>.Create(items, total, filter.Page, filter.PageSize));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var doc = await _documentService.GetByIdAsync(id);
        return Ok(ApiResponse<DocumentResponseDto>.Ok(doc));
    }

    [HttpGet("{id:int}/file")]
    [AllowAnonymous]
    public async Task<IActionResult> GetFile(int id)
    {
        var (stream, contentType, fileName) = await _documentService.GetFileStreamAsync(id);
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(stream, contentType, enableRangeProcessing: true);
    }

    [HttpGet("{id:int}/download")]
    [AllowAnonymous]
    public async Task<IActionResult> Download(int id)
    {
        var (stream, contentType, fileName) = await _documentService.GetFileStreamAsync(id);
        return File(stream, contentType, fileName, enableRangeProcessing: true);
    }

    [HttpPost("upload")]
    [Authorize(Policy = Policies.SupervisorOrAbove)]
    [RequestSizeLimit(100_000_000)]
    public async Task<IActionResult> Upload(
        IFormFile? file,
        [FromQuery] int? projectId,
        [FromQuery] string? category,
        [FromQuery] string? relatedEntity,
        [FromQuery] int? relatedEntityId,
        [FromQuery] int? orgId = null)
    {
        // 1. Resolve file from parameter or multipart collection
        file ??= Request.Form.Files.FirstOrDefault();
        if (file == null)
            throw new BadRequestException("No file was attached for upload. Please select a file.");

        // 2. Also check if values were passed in the FormData body
        if (!orgId.HasValue && Request.Form.TryGetValue("orgId", out var oVal) && int.TryParse(oVal, out var parsedOrgId))
            orgId = parsedOrgId;

        if (!projectId.HasValue && Request.Form.TryGetValue("projectId", out var pVal) && int.TryParse(pVal, out var parsedProj))
            projectId = parsedProj;

        if (string.IsNullOrWhiteSpace(category) && Request.Form.TryGetValue("category", out var cVal))
            category = cVal.ToString();

        if (string.IsNullOrWhiteSpace(relatedEntity) && Request.Form.TryGetValue("relatedEntity", out var rVal))
            relatedEntity = rVal.ToString();

        if (!relatedEntityId.HasValue && Request.Form.TryGetValue("relatedEntityId", out var rIdVal) && int.TryParse(rIdVal, out var parsedRelId))
            relatedEntityId = parsedRelId;

        var doc = await _documentService.UploadAsync(file, projectId, category, relatedEntity,
            relatedEntityId, _currentUser, orgId);
        return StatusCode(201, ApiResponse<DocumentResponseDto>.Ok(doc, "Document uploaded to SiteSync Vault successfully"));
    }

    [HttpPost("{id:int}/replace")]
    [HttpPut("{id:int}/replace")]
    [Authorize(Policy = Policies.SupervisorOrAbove)]
    [RequestSizeLimit(100_000_000)]
    public async Task<IActionResult> Replace(int id, IFormFile? file)
    {
        file ??= Request.Form.Files.FirstOrDefault();
        if (file == null)
            throw new BadRequestException("No replacement file was attached. Please select a file.");

        var doc = await _documentService.ReplaceAsync(id, file, _currentUser);
        return Ok(ApiResponse<DocumentResponseDto>.Ok(doc, "Document replaced in SiteSync Vault successfully"));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    public async Task<IActionResult> Delete(int id)
    {
        await _documentService.DeleteAsync(id);
        return Ok(ApiResponse<string>.Ok("", "Document deleted successfully"));
    }
}
