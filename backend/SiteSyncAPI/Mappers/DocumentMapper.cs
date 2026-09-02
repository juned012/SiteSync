using SiteSync.API.DTOs.Documents;
using SiteSync.API.Models;

namespace SiteSync.API.Mappers;

public static class DocumentMapper
{
    public static DocumentResponseDto ToResponse(Document d) => new()
    {
        Id = d.Id,
        OrgId = d.OrgId,
        ProjectId = d.ProjectId,
        ProjectName = d.ProjectName,
        RelatedEntity = d.RelatedEntity,
        RelatedEntityId = d.RelatedEntityId,
        FileName = d.FileName,
        FileUrl = d.FileUrl,
        FileType = d.FileType,
        FileSizeBytes = d.FileSizeBytes,
        Category = d.Category,
        UploadedBy = d.UploadedBy,
        UploadedByName = d.UploadedByName,
        CreatedAt = d.CreatedAt
    };
}
