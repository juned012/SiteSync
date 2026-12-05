using SiteSync.API.DTOs.Materials;
using SiteSync.API.Models;

namespace SiteSync.API.Mappers;

public static class MaterialMapper
{
    public static MaterialResponseDto ToResponse(Material m) => new()
    {
        Id = m.Id,
        OrgId = m.OrgId,
        Name = m.Name,
        MaterialCode = m.MaterialCode,
        Category = m.Category,
        Unit = m.Unit,
        AvailableQty = m.AvailableQty,
        MinStockLevel = m.MinStockLevel,
        UnitPrice = m.UnitPrice,
        Supplier = m.Supplier,
        StorageLocation = m.StorageLocation,
        IsActive = m.IsActive,
        IsLowStock = m.IsLowStock,
        CreatedAt = m.CreatedAt
    };

    public static StockMovementResponseDto ToMovementResponse(StockMovement sm) => new()
    {
        Id = sm.Id,
        MaterialId = sm.MaterialId,
        MaterialName = sm.MaterialName,
        ProjectId = sm.ProjectId,
        ProjectName = sm.ProjectName,
        MovementType = sm.MovementType,
        Quantity = sm.Quantity,
        Notes = sm.Notes,
        MovedBy = sm.MovedBy,
        MovedByName = sm.MovedByName,
        CreatedAt = sm.CreatedAt
    };

    public static MaterialRequestResponseDto ToRequestResponse(MaterialRequest r) => new()
    {
        Id = r.Id,
        OrgId = r.OrgId,
        ProjectId = r.ProjectId,
        ProjectName = r.ProjectName,
        MaterialId = r.MaterialId,
        MaterialName = r.MaterialName,
        MaterialCode = r.MaterialCode,
        Unit = r.Unit,
        RequestedQty = r.RequestedQty,
        IssuedQty = r.IssuedQty,
        Reason = r.Reason,
        Status = r.Status,
        RequestedBy = r.RequestedBy,
        RequestedByName = r.RequestedByName,
        ReviewedBy = r.ReviewedBy,
        ReviewedByName = r.ReviewedByName,
        ReviewRemarks = r.ReviewRemarks,
        IssuedDate = r.IssuedDate,
        CreatedAt = r.CreatedAt
    };
}
