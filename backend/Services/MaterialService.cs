using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.Common.Caching;
using SiteSync.API.Common.Security;
using SiteSync.API.DTOs.Materials;
using SiteSync.API.Mappers;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Services;

public interface IMaterialService
{
    Task<(IEnumerable<MaterialResponseDto> Items, int Total)> GetAllAsync(MaterialFilterDto filter, ICurrentUserService currentUser);
    Task<MaterialResponseDto> GetByIdAsync(int id);
    Task<MaterialResponseDto> CreateAsync(CreateMaterialDto dto, ICurrentUserService currentUser);
    Task<string> GetNextMaterialCodeAsync(ICurrentUserService currentUser);
    Task UpdateAsync(int id, UpdateMaterialDto dto, ICurrentUserService currentUser);
    Task DeleteAsync(int id, ICurrentUserService currentUser);
    Task RecordMovementAsync(StockMovementDto dto, ICurrentUserService currentUser);
    Task<IEnumerable<StockMovementResponseDto>> GetMovementsAsync(int materialId);
    Task<IEnumerable<StockMovementResponseDto>> GetAllMovementsAsync(ICurrentUserService currentUser);
    Task<IEnumerable<MaterialResponseDto>> GetLowStockAsync(ICurrentUserService currentUser);
    Task<(IEnumerable<MaterialRequestResponseDto> Items, int Total)> GetRequestsAsync(MaterialRequestFilterDto filter, ICurrentUserService currentUser);
    Task<MaterialRequestResponseDto> CreateRequestAsync(CreateMaterialRequestDto dto, ICurrentUserService currentUser);
    Task ReviewRequestAsync(int id, ReviewMaterialRequestDto dto, ICurrentUserService currentUser);
}

public class MaterialService : IMaterialService
{
    private readonly IMaterialRepository _materials;
    private readonly IMaterialRequestRepository _requests;
    private readonly INotificationRepository _notifications;
    private readonly IAuditLogRepository _audit;
    private readonly ISubscriptionEnforcementService _enforcement;
    private readonly ICacheService _cache;

    public MaterialService(
        IMaterialRepository materials,
        IMaterialRequestRepository requests,
        INotificationRepository notifications,
        IAuditLogRepository audit,
        ISubscriptionEnforcementService enforcement,
        ICacheService cache)
    {
        _materials = materials;
        _requests = requests;
        _notifications = notifications;
        _audit = audit;
        _enforcement = enforcement;
        _cache = cache;
    }

    public async Task<string> GetNextMaterialCodeAsync(ICurrentUserService currentUser)
    {
        var orgId = currentUser.OrgId ?? 1;
        return await _materials.GenerateNextMaterialCodeAsync(orgId);
    }

    public async Task<(IEnumerable<MaterialResponseDto> Items, int Total)> GetAllAsync(MaterialFilterDto filter, ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);
        var filterHash = CacheFilterHelper.GetFilterHash(filter);
        var cacheKey = CacheKeys.Materials.List(orgId, filterHash);

        var cached = await _cache.GetOrCreateAsync(
            cacheKey,
            async () =>
            {
                var items = (await _materials.GetByFilterAsync(orgId, filter)).Select(MaterialMapper.ToResponse).ToList();
                var total = await _materials.GetCountAsync(orgId, filter);
                return (Items: items, Total: total);
            },
            CacheDurations.Operational,
            CacheDurations.OperationalSliding);

        return (cached.Items, cached.Total);
    }

    public async Task<MaterialResponseDto> GetByIdAsync(int id)
    {
        var cacheKey = CacheKeys.Materials.ById(id);
        var m = await _cache.GetOrCreateAsync(
            cacheKey,
            async () => await _materials.GetByIdAsync(id),
            CacheDurations.Operational,
            CacheDurations.OperationalSliding) ?? throw new NotFoundException("Material", id);

        return MaterialMapper.ToResponse(m);
    }

    public async Task<MaterialResponseDto> CreateAsync(CreateMaterialDto dto, ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);

        if (!currentUser.IsSuperAdmin)
            await _enforcement.EnforceFeatureAccessAsync(orgId, "materials");

        var materialCode = !string.IsNullOrWhiteSpace(dto.MaterialCode)
            ? dto.MaterialCode.Trim()
            : await _materials.GenerateNextMaterialCodeAsync(orgId);

        var material = new Material
        {
            OrgId = orgId,
            Name = dto.Name,
            MaterialCode = materialCode,
            Category = dto.Category,
            Unit = dto.Unit,
            AvailableQty = dto.AvailableQty,
            MinStockLevel = dto.MinStockLevel,
            UnitPrice = dto.UnitPrice,
            Supplier = dto.Supplier,
            StorageLocation = dto.StorageLocation
        };
        var id = await _materials.CreateAsync(material);

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = orgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Created,
            Entity = "Materials",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Added material '{dto.Name}' ({dto.Category})",
                payload: dto
            )
        });

        _cache.RemoveByPrefix(CacheKeys.Materials.OrgPrefix(orgId));
        _cache.Remove(CacheKeys.Materials.LowStock(orgId));
        _cache.Remove(CacheKeys.Dashboard.Admin(orgId));

        var created = await _materials.GetByIdAsync(id);
        return MaterialMapper.ToResponse(created!);
    }

    public async Task UpdateAsync(int id, UpdateMaterialDto dto, ICurrentUserService currentUser)
    {
        var m = await _materials.GetByIdAsync(id) ?? throw new NotFoundException("Material", id);

        var diffs = new Dictionary<string, object>();
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Name", m.Name, dto.Name);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "MaterialCode", m.MaterialCode, dto.MaterialCode);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Category", m.Category, dto.Category);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Unit", m.Unit, dto.Unit);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "AvailableQty", m.AvailableQty, dto.AvailableQty);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "MinStockLevel", m.MinStockLevel, dto.MinStockLevel);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "UnitPrice", m.UnitPrice, dto.UnitPrice);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Supplier", m.Supplier, dto.Supplier);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "StorageLocation", m.StorageLocation, dto.StorageLocation);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "IsActive", m.IsActive, dto.IsActive);

        m.Name = dto.Name;
        m.MaterialCode = dto.MaterialCode;
        m.Category = dto.Category;
        m.Unit = dto.Unit;
        m.AvailableQty = dto.AvailableQty;
        m.MinStockLevel = dto.MinStockLevel;
        m.UnitPrice = dto.UnitPrice;
        m.Supplier = dto.Supplier;
        m.StorageLocation = dto.StorageLocation;
        m.IsActive = dto.IsActive;

        await _materials.UpdateAsync(m);
        _cache.Remove(CacheKeys.Materials.ById(id));
        _cache.RemoveByPrefix(CacheKeys.Materials.OrgPrefix(m.OrgId));
        _cache.Remove(CacheKeys.Materials.LowStock(m.OrgId));
        _cache.Remove(CacheKeys.Dashboard.Admin(m.OrgId));

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = currentUser.OrgId ?? m.OrgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Updated,
            Entity = "Materials",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Updated material '{m.Name}'",
                payload: dto,
                diffs: diffs
            )
        });
    }

    public async Task DeleteAsync(int id, ICurrentUserService currentUser)
    {
        var m = await _materials.GetByIdAsync(id) ?? throw new NotFoundException("Material", id);
        await _materials.DeleteAsync(id);

        _cache.Remove(CacheKeys.Materials.ById(id));
        _cache.Remove(CacheKeys.Materials.Movements(id));
        _cache.RemoveByPrefix(CacheKeys.Materials.OrgPrefix(m.OrgId));
        _cache.Remove(CacheKeys.Materials.LowStock(m.OrgId));
        _cache.Remove(CacheKeys.Dashboard.Admin(m.OrgId));

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = currentUser.OrgId ?? m.OrgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Deleted,
            Entity = "Materials",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Deleted material '{m.Name}' ({m.MaterialCode})",
                previousState: m
            )
        });
    }

    public async Task RecordMovementAsync(StockMovementDto dto, ICurrentUserService currentUser)
    {
        var material = await _materials.GetByIdAsync(dto.MaterialId)
            ?? throw new NotFoundException("Material", dto.MaterialId);

        if (!currentUser.IsSuperAdmin)
            await _enforcement.EnforceFeatureAccessAsync(material.OrgId, "materials");

        var oldQty = material.AvailableQty;
        var newQty = dto.MovementType == "IN"
            ? material.AvailableQty + dto.Quantity
            : material.AvailableQty - dto.Quantity;

        if (newQty < 0)
            throw new BadRequestException("Insufficient stock. Current quantity: " + material.AvailableQty);

        await _materials.CreateMovementAsync(new StockMovement
        {
            MaterialId = dto.MaterialId,
            ProjectId = dto.ProjectId,
            MovementType = dto.MovementType,
            Quantity = dto.Quantity,
            Notes = dto.Notes,
            MovedBy = currentUser.UserId
        });
        await _materials.UpdateStockAsync(dto.MaterialId, newQty);

        _cache.Remove(CacheKeys.Materials.ById(dto.MaterialId));
        _cache.Remove(CacheKeys.Materials.Movements(dto.MaterialId));
        _cache.RemoveByPrefix(CacheKeys.Materials.OrgPrefix(material.OrgId));
        _cache.Remove(CacheKeys.Materials.LowStock(material.OrgId));
        _cache.Remove(CacheKeys.Materials.AllMovements(material.OrgId));
        _cache.Remove(CacheKeys.Dashboard.Admin(material.OrgId));

        var diffs = new Dictionary<string, object>
        {
            ["AvailableQty"] = new { Old = oldQty, New = newQty }
        };

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = currentUser.OrgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.StockMovement,
            Entity = "Materials",
            EntityId = dto.MaterialId,
            Details = AuditPayloadBuilder.Build(
                summary: $"Recorded {dto.MovementType} movement of {dto.Quantity} {material.Unit} for '{material.Name}'",
                payload: dto,
                diffs: diffs
            )
        });
    }

    public async Task<IEnumerable<StockMovementResponseDto>> GetMovementsAsync(int materialId)
    {
        return await _cache.GetOrCreateAsync(
            CacheKeys.Materials.Movements(materialId),
            async () => (await _materials.GetMovementsAsync(materialId)).Select(MaterialMapper.ToMovementResponse).ToList(),
            CacheDurations.Operational,
            CacheDurations.OperationalSliding);
    }

    public async Task<IEnumerable<StockMovementResponseDto>> GetAllMovementsAsync(ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);
        return await _cache.GetOrCreateAsync(
            CacheKeys.Materials.AllMovements(orgId),
            async () => (await _materials.GetAllMovementsAsync(orgId)).Select(MaterialMapper.ToMovementResponse).ToList(),
            CacheDurations.Operational,
            CacheDurations.OperationalSliding);
    }

    public async Task<IEnumerable<MaterialResponseDto>> GetLowStockAsync(ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);
        return await _cache.GetOrCreateAsync(
            CacheKeys.Materials.LowStock(orgId),
            async () => (await _materials.GetLowStockAsync(orgId)).Select(MaterialMapper.ToResponse).ToList(),
            CacheDurations.Operational,
            CacheDurations.OperationalSliding);
    }

    public async Task<(IEnumerable<MaterialRequestResponseDto> Items, int Total)> GetRequestsAsync(MaterialRequestFilterDto filter, ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);
        var filterHash = CacheFilterHelper.GetFilterHash(filter);
        var cacheKey = CacheKeys.Materials.Requests(orgId, filterHash);

        var cached = await _cache.GetOrCreateAsync(
            cacheKey,
            async () =>
            {
                var items = (await _requests.GetByFilterAsync(orgId, filter)).Select(MaterialMapper.ToRequestResponse).ToList();
                var total = await _requests.GetCountAsync(orgId, filter);
                return (Items: items, Total: total);
            },
            CacheDurations.Operational,
            CacheDurations.OperationalSliding);

        return (cached.Items, cached.Total);
    }

    public async Task<MaterialRequestResponseDto> CreateRequestAsync(CreateMaterialRequestDto dto, ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);

        if (!currentUser.IsSuperAdmin)
            await _enforcement.EnforceFeatureAccessAsync(orgId, "materials");

        var request = new MaterialRequest
        {
            OrgId = orgId,
            ProjectId = dto.ProjectId,
            MaterialId = dto.MaterialId,
            RequestedQty = dto.RequestedQty,
            Reason = dto.Reason,
            Status = AppConstants.MaterialRequestStatus.Pending,
            RequestedBy = currentUser.UserId
        };
        var id = await _requests.CreateAsync(request);
        _cache.RemoveByPrefix(CacheKeys.Materials.OrgPrefix(orgId));

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = orgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Created,
            Entity = "MaterialRequests",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Submitted material request for {dto.RequestedQty} units of material #{dto.MaterialId}",
                payload: dto
            )
        });

        // Notify the user themselves
        await _notifications.CreateAsync(new Notification
        {
            OrgId = orgId,
            UserId = currentUser.UserId,
            Title = "Material Request Submitted 📦",
            Message = $"Your request for {dto.RequestedQty} units for Project #{dto.ProjectId} was submitted successfully.",
            Type = AppConstants.NotificationType.MaterialRequest,
            ReferenceEntity = "MaterialRequest",
            ReferenceId = id
        });

        var created = await _requests.GetByIdAsync(id);
        return MaterialMapper.ToRequestResponse(created!);
    }

    public async Task ReviewRequestAsync(int id, ReviewMaterialRequestDto dto, ICurrentUserService currentUser)
    {
        var req = await _requests.GetByIdAsync(id) ?? throw new NotFoundException("MaterialRequest", id);

        var issuedQty = dto.IssuedQty ?? (dto.Status == AppConstants.MaterialRequestStatus.Approved ? req.RequestedQty : (decimal?)null);
        var issuedDate = dto.Status == AppConstants.MaterialRequestStatus.Approved ? DateTime.UtcNow : (DateTime?)null;

        await _requests.UpdateStatusAsync(id, dto.Status, currentUser.UserId, dto.ReviewRemarks, issuedQty, issuedDate);
        _cache.RemoveByPrefix(CacheKeys.Materials.OrgPrefix(req.OrgId));

        // If approved and issued, record outgoing stock movement automatically
        if (dto.Status == AppConstants.MaterialRequestStatus.Approved && issuedQty.HasValue && issuedQty.Value > 0)
        {
            await RecordMovementAsync(new StockMovementDto
            {
                MaterialId = req.MaterialId,
                ProjectId = req.ProjectId,
                MovementType = "OUT",
                Quantity = issuedQty.Value,
                Notes = $"Auto-deducted for approved Material Request #{id}"
            }, currentUser);
        }

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = currentUser.OrgId ?? req.OrgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.StatusChanged,
            Entity = "MaterialRequests",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Reviewed material request #{id} -> {dto.Status}",
                payload: new { dto.Status, dto.ReviewRemarks, IssuedQty = issuedQty }
            )
        });

        // Notify the requester
        await _notifications.CreateAsync(new Notification
        {
            OrgId = req.OrgId,
            UserId = req.RequestedBy,
            Title = $"Material Request {dto.Status} 📦",
            Message = $"Your request for {req.RequestedQty} {req.MaterialName} was {dto.Status.ToLower()} by {currentUser.FullName}. {dto.ReviewRemarks}",
            Type = AppConstants.NotificationType.MaterialApproval,
            ReferenceEntity = "MaterialRequest",
            ReferenceId = id
        });
    }
}
