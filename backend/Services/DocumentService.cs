using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.Common.Caching;
using SiteSync.API.DTOs.Documents;
using SiteSync.API.Mappers;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;
using Microsoft.AspNetCore.Http;

namespace SiteSync.API.Services;

public interface IDocumentService
{
    Task<(IEnumerable<DocumentResponseDto> Items, int Total)> GetAllAsync(DocumentFilterDto filter, ICurrentUserService currentUser);
    Task<DocumentResponseDto> GetByIdAsync(int id);
    Task<DocumentResponseDto> UploadAsync(IFormFile file, int? projectId, string? category, string? relatedEntity, int? relatedEntityId, ICurrentUserService currentUser);
    Task DeleteAsync(int id);
    Task<(Stream Stream, string ContentType, string FileName)> GetFileStreamAsync(int id);
}

public class DocumentService : IDocumentService
{
    private readonly IDocumentRepository _documents;
    private readonly IAuditLogRepository _audit;
    private readonly ICloudinaryService _cloudinary;
    private readonly IProjectRepository _projects;
    private readonly IOrganizationRepository _organizations;
    private readonly ISubscriptionEnforcementService _enforcement;
    private readonly ICacheService _cache;

    public DocumentService(
        IDocumentRepository documents,
        IAuditLogRepository audit,
        ICloudinaryService cloudinary,
        IProjectRepository projects,
        IOrganizationRepository organizations,
        ISubscriptionEnforcementService enforcement,
        ICacheService cache)
    {
        _documents = documents;
        _audit = audit;
        _cloudinary = cloudinary;
        _projects = projects;
        _organizations = organizations;
        _enforcement = enforcement;
        _cache = cache;
    }

    public async Task<(IEnumerable<DocumentResponseDto> Items, int Total)> GetAllAsync(DocumentFilterDto filter, ICurrentUserService currentUser)
    {
        int orgId = currentUser.OrgId ?? 0;
        if (orgId == 0 && filter.ProjectId.HasValue)
        {
            var p = await _projects.GetByIdAsync(filter.ProjectId.Value);
            if (p != null) orgId = p.OrgId;
        }

        var cacheKey = CacheKeys.Documents.List(orgId, CacheFilterHelper.ComputeHash(filter));

        return await _cache.GetOrCreateAsync(
            cacheKey,
            async () =>
            {
                var items = await _documents.GetByFilterAsync(orgId, filter);
                var total = await _documents.GetCountAsync(orgId, filter);
                return (items.Select(DocumentMapper.ToResponse), total);
            },
            CacheDurations.Documents,
            CacheDurations.DocumentsSliding
        );
    }

    public async Task<DocumentResponseDto> GetByIdAsync(int id)
    {
        var cacheKey = CacheKeys.Documents.ById(id);

        return await _cache.GetOrCreateAsync(
            cacheKey,
            async () =>
            {
                var doc = await _documents.GetByIdAsync(id) ?? throw new NotFoundException("Document", id);
                return DocumentMapper.ToResponse(doc);
            },
            CacheDurations.Documents,
            CacheDurations.DocumentsSliding
        );
    }

    public async Task<DocumentResponseDto> UploadAsync(IFormFile file, int? projectId, string? category,
        string? relatedEntity, int? relatedEntityId, ICurrentUserService currentUser)
    {
        if (file == null || file.Length == 0)
            throw new BadRequestException("Please select a file to upload.");

        // Validate file size (max 50 MB for Cloudinary)
        if (file.Length > 50 * 1024 * 1024)
            throw new BadRequestException("File size cannot exceed 50 MB");

        // Resolve Organization Context
        int orgId = currentUser.OrgId ?? 0;
        if (orgId == 0 && projectId.HasValue)
        {
            var proj = await _projects.GetByIdAsync(projectId.Value);
            if (proj != null) orgId = proj.OrgId;
        }

        if (orgId == 0 && currentUser.IsSuperAdmin)
        {
            var orgs = await _organizations.GetAllAsync(new DTOs.Organizations.OrganizationFilterDto { Page = 1, PageSize = 1 });
            if (orgs != null && orgs.Any()) orgId = orgs.First().Id;
        }

        if (orgId == 0)
            throw new BadRequestException("Organization context is missing. Please select a valid Project / Site.");

        // Enforce subscription document feature & storage quota before CDN upload
        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceFeatureAccessAsync(orgId, "documents");
            await _enforcement.EnforceStorageQuotaAsync(orgId, file.Length);
        }

        var cleanCat = string.IsNullOrWhiteSpace(category) ? "documents" : category.ToLowerInvariant();
        var folder = $"sitesync/org_{orgId}/{cleanCat}";

        // Upload exclusively to Cloudinary CDN
        var cloudResult = await _cloudinary.UploadAsync(file, folder);

        var document = new Document
        {
            OrgId = orgId,
            ProjectId = projectId,
            RelatedEntity = relatedEntity,
            RelatedEntityId = relatedEntityId,
            FileName = file.FileName,
            FileUrl = cloudResult.SecureUrl,
            FileType = cloudResult.FileType,
            FileSizeBytes = cloudResult.FileSizeBytes > 0 ? cloudResult.FileSizeBytes : file.Length,
            Category = string.IsNullOrWhiteSpace(category) ? "DRAWING" : category,
            UploadedBy = currentUser.UserId > 0 ? currentUser.UserId : 1
        };

        var id = await _documents.CreateAsync(document);

        // Invalidate document metadata lists and subscription storage quota usage cache
        _cache.RemoveByPrefix(CacheKeys.Documents.OrgPrefix(orgId));
        _cache.Remove(CacheKeys.Subscriptions.UsageByOrg(orgId));

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = orgId,
            UserId = currentUser.UserId > 0 ? currentUser.UserId : null,
            Action = AppConstants.AuditAction.Created,
            Entity = "Documents",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Uploaded {document.Category.ToLower()} asset '{file.FileName}' ({(file.Length / 1024.0):F1} KB) to Cloudinary CDN",
                payload: new
                {
                    document.Id,
                    document.FileName,
                    document.FileUrl,
                    document.FileType,
                    document.FileSizeBytes,
                    document.Category,
                    document.ProjectId,
                    document.RelatedEntity,
                    document.RelatedEntityId
                }
            )
        });

        var created = await _documents.GetByIdAsync(id);
        return DocumentMapper.ToResponse(created!);
    }

    public async Task<(Stream Stream, string ContentType, string FileName)> GetFileStreamAsync(int id)
    {
        var doc = await _documents.GetByIdAsync(id) ?? throw new NotFoundException("Document", id);

        var ext = Path.GetExtension(doc.FileName).ToLowerInvariant();
        var contentType = ext switch
        {
            ".pdf" => "application/pdf",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".gif" => "image/gif",
            ".svg" => "image/svg+xml",
            ".bmp" => "image/bmp",
            ".dwg" => "application/acad",
            ".dxf" => "application/dxf",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".xls" => "application/vnd.ms-excel",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".ppt" => "application/vnd.ms-powerpoint",
            ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            ".txt" => "text/plain",
            ".csv" => "text/csv",
            ".zip" => "application/zip",
            ".rar" => "application/x-rar-compressed",
            ".7z" => "application/x-7z-compressed",
            _ => !string.IsNullOrWhiteSpace(doc.FileType) ? doc.FileType : "application/octet-stream"
        };

        // Stream asset directly from Cloudinary CDN
        if (string.IsNullOrWhiteSpace(doc.FileUrl))
            throw new NotFoundException("Document file URL", id);

        var stream = await _cloudinary.DownloadStreamAsync(doc.FileUrl);
        return (stream, contentType, doc.FileName);
    }

    public async Task DeleteAsync(int id)
    {
        var doc = await _documents.GetByIdAsync(id);
        if (doc != null && !string.IsNullOrWhiteSpace(doc.FileUrl))
        {
            // Extract publicId if it's a Cloudinary URL
            try
            {
                var uri = new Uri(doc.FileUrl);
                if (uri.Host.Contains("cloudinary.com", StringComparison.OrdinalIgnoreCase))
                {
                    var segments = uri.AbsolutePath.Split('/');
                    var uploadIdx = Array.FindIndex(segments, s => s.Equals("upload", StringComparison.OrdinalIgnoreCase));
                    if (uploadIdx >= 0 && segments.Length > uploadIdx + 2)
                    {
                        var relevantSegments = segments.Skip(uploadIdx + 2);
                        var pathWithExt = string.Join("/", relevantSegments);
                        var publicId = Path.ChangeExtension(pathWithExt, null);
                        var isRaw = uri.AbsolutePath.Contains("/raw/", StringComparison.OrdinalIgnoreCase);
                        await _cloudinary.DeleteAsync(publicId, isRaw ? "raw" : "image");
                    }
                }
            }
            catch
            {
                // Ignore parsing errors
            }

            await _audit.CreateAsync(new AuditLog
            {
                OrgId = doc.OrgId,
                Action = AppConstants.AuditAction.Deleted,
                Entity = "Documents",
                EntityId = id,
                Details = AuditPayloadBuilder.Build(
                    summary: $"Deleted document asset '{doc.FileName}' from Cloudinary CDN",
                    previousState: doc
                )
            });
        }

        await _documents.DeleteAsync(id);

        if (doc != null)
        {
            _cache.Remove(CacheKeys.Documents.ById(id));
            _cache.RemoveByPrefix(CacheKeys.Documents.OrgPrefix(doc.OrgId));
            _cache.Remove(CacheKeys.Subscriptions.UsageByOrg(doc.OrgId));
        }
    }
}

