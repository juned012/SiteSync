using System.ComponentModel.DataAnnotations;

namespace SiteSync.API.DTOs.Documents;

public class DocumentResponseDto
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public int? ProjectId { get; set; }
    public string? ProjectName { get; set; }
    public string? RelatedEntity { get; set; }
    public int? RelatedEntityId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public string? FileType { get; set; }
    public long FileSizeBytes { get; set; }
    public string? Category { get; set; }
    public int UploadedBy { get; set; }
    public string? UploadedByName { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class DocumentFilterDto
{
    public int? ProjectId { get; set; }
    public string? Category { get; set; }
    public string? RelatedEntity { get; set; }
    public int? RelatedEntityId { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}
