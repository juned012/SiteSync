namespace SiteSync.API.Models;

public class Document
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public int? ProjectId { get; set; }
    public string? RelatedEntity { get; set; }
    public int? RelatedEntityId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public string? FileType { get; set; }
    public long FileSizeBytes { get; set; }
    public string? Category { get; set; }
    public int UploadedBy { get; set; }
    public DateTime CreatedAt { get; set; }

    // Joined
    public string? ProjectName { get; set; }
    public string? UploadedByName { get; set; }
}
