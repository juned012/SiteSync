using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.Common.Caching;
using SiteSync.API.Common.Formatters;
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
    Task<DocumentResponseDto> UploadAsync(IFormFile file, int? projectId, string? category, string? relatedEntity, int? relatedEntityId, ICurrentUserService currentUser, int? targetOrgId = null);
    Task<DocumentResponseDto> ReplaceAsync(int id, IFormFile file, ICurrentUserService currentUser);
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
        string? relatedEntity, int? relatedEntityId, ICurrentUserService currentUser, int? targetOrgId = null)
    {
        if (file == null || file.Length == 0)
            throw new BadRequestException("Please select a file to upload.");

        // Validate file size (max 50 MB for Cloudinary)
        if (file.Length > 50 * 1024 * 1024)
            throw new BadRequestException("File size cannot exceed 50 MB");

        // Resolve Organization Context
        int orgId = currentUser.OrgId ?? 0;
        if (currentUser.IsSuperAdmin && targetOrgId.HasValue && targetOrgId.Value > 0)
        {
            orgId = targetOrgId.Value;
        }

        if (projectId.HasValue)
        {
            var proj = await _projects.GetByIdAsync(projectId.Value)
                ?? throw new NotFoundException("Project", projectId.Value);

            if (orgId != 0 && proj.OrgId != orgId && !currentUser.IsSuperAdmin)
                throw new ForbiddenException("You do not have access to the specified project.");

            if (orgId == 0) orgId = proj.OrgId;
        }

        if (orgId == 0 && currentUser.IsSuperAdmin)
        {
            var orgs = await _organizations.GetAllAsync(new DTOs.Organizations.OrganizationFilterDto { Page = 1, PageSize = 1 });
            if (orgs != null && orgs.Any()) orgId = orgs.First().Id;
        }

        if (orgId == 0)
            throw new BadRequestException("Organization context is missing. Please select a valid Project / Site.");

        // 1. Enforce subscription document feature & atomically reserve storage quota before CDN upload
        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceFeatureAccessAsync(orgId, "documents");
        }

        // Storage quota is an organization-wide limit that strictly applies to all uploads into that org
        Guid? reservationId = await _enforcement.EnforceAndReserveStorageQuotaAsync(orgId, file.Length);

        var cleanCat = string.IsNullOrWhiteSpace(category) ? "documents" : category.ToLowerInvariant();
        var folder = $"sitesync/org_{orgId}/{cleanCat}";

        CloudinaryUploadResult? cloudResult = null;
        try
        {
            // 2. Upload exclusively to Cloudinary CDN
            cloudResult = await _cloudinary.UploadAsync(file, folder);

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

            // 3. Confirm successful storage & commit: release reservation now that document is in database
            if (reservationId.HasValue)
            {
                await _enforcement.ReleaseStorageReservationAsync(reservationId.Value);
                reservationId = null;
            }

            // Invalidate document metadata lists and subscription storage quota usage cache
            _cache.RemoveByPrefix(CacheKeys.Documents.OrgPrefix(orgId));
            _cache.Remove(CacheKeys.Subscriptions.UsageByOrg(orgId));
            _cache.Remove(CacheKeys.Dashboard.Admin(orgId));

            await _audit.CreateAsync(new AuditLog
            {
                OrgId = orgId,
                UserId = currentUser.UserId > 0 ? currentUser.UserId : null,
                Action = AppConstants.AuditAction.Created,
                Entity = "Documents",
                EntityId = id,
                Details = AuditPayloadBuilder.Build(
                    summary: $"Uploaded {document.Category.ToLower()} asset '{file.FileName}' ({StorageFormatter.FormatBytes(document.FileSizeBytes)}) to SiteSync Vault",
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
        catch
        {
            // Upload failure safety: immediately release reservation so 0 bytes are charged
            if (reservationId.HasValue)
            {
                try { await _enforcement.ReleaseStorageReservationAsync(reservationId.Value); } catch { }
            }
            throw;
        }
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

    public async Task<DocumentResponseDto> ReplaceAsync(int id, IFormFile file, ICurrentUserService currentUser)
    {
        if (file == null || file.Length == 0)
            throw new BadRequestException("Please select a valid replacement file.");

        if (file.Length > 50 * 1024 * 1024)
            throw new BadRequestException("File size cannot exceed 50 MB");

        var doc = await _documents.GetByIdAsync(id) ?? throw new NotFoundException("Document", id);

        // Security / Tenant Isolation
        if (!currentUser.IsSuperAdmin && (currentUser.OrgId == null || doc.OrgId != currentUser.OrgId.Value))
            throw new ForbiddenException("You do not have access to replace this document.");

        int orgId = doc.OrgId;

        // Quota check: validate difference (netDelta)
        long netDelta = file.Length - doc.FileSizeBytes;
        Guid? reservationId = null;

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceFeatureAccessAsync(orgId, "documents");
        }

        if (netDelta > 0)
        {
            reservationId = await _enforcement.EnforceAndReserveStorageQuotaAsync(orgId, netDelta);
        }

        var cleanCat = string.IsNullOrWhiteSpace(doc.Category) ? "documents" : doc.Category.ToLowerInvariant();
        var folder = $"sitesync/org_{orgId}/{cleanCat}";

        CloudinaryUploadResult? cloudResult = null;
        string oldFileUrl = doc.FileUrl;
        long oldSize = doc.FileSizeBytes;

        try
        {
            cloudResult = await _cloudinary.UploadAsync(file, folder);

            doc.FileName = file.FileName;
            doc.FileUrl = cloudResult.SecureUrl;
            doc.FileType = cloudResult.FileType;
            doc.FileSizeBytes = cloudResult.FileSizeBytes > 0 ? cloudResult.FileSizeBytes : file.Length;

            await _documents.UpdateAsync(doc);

            if (reservationId.HasValue)
            {
                await _enforcement.ReleaseStorageReservationAsync(reservationId.Value);
                reservationId = null;
            }

            // Cleanup old external file asynchronously
            _ = Task.Run(async () =>
            {
                try
                {
                    if (!string.IsNullOrWhiteSpace(oldFileUrl))
                    {
                        var uri = new Uri(oldFileUrl);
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
                }
                catch { }
            });

            _cache.Remove(CacheKeys.Documents.ById(id));
            _cache.RemoveByPrefix(CacheKeys.Documents.OrgPrefix(orgId));
            _cache.Remove(CacheKeys.Subscriptions.UsageByOrg(orgId));
            _cache.Remove(CacheKeys.Dashboard.Admin(orgId));

            await _audit.CreateAsync(new AuditLog
            {
                OrgId = orgId,
                UserId = currentUser.UserId > 0 ? currentUser.UserId : null,
                Action = AppConstants.AuditAction.Updated,
                Entity = "Documents",
                EntityId = id,
                Details = AuditPayloadBuilder.Build(
                    summary: $"Replaced document '{doc.FileName}' (Old: {StorageFormatter.FormatBytes(oldSize)}, New: {StorageFormatter.FormatBytes(doc.FileSizeBytes)}, Net change: {(netDelta >= 0 ? "+" : "")}{StorageFormatter.FormatBytes(Math.Abs(netDelta))})",
                    payload: new { DocumentId = id, doc.FileName, doc.FileSizeBytes, OldSize = oldSize, NetDelta = netDelta }
                )
            });

            var updated = await _documents.GetByIdAsync(id);
            return DocumentMapper.ToResponse(updated!);
        }
        catch
        {
            if (reservationId.HasValue)
            {
                try { await _enforcement.ReleaseStorageReservationAsync(reservationId.Value); } catch { }
            }
            throw;
        }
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
                    summary: $"Deleted document asset '{doc.FileName}' from SiteSync Vault",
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
            _cache.Remove(CacheKeys.Dashboard.Admin(doc.OrgId));
        }
    }
}

