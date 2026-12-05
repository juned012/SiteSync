namespace SiteSync.API.Models;

public class Material
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? MaterialCode { get; set; }
    public string? Category { get; set; }
    public string Unit { get; set; } = "KG";
    public decimal AvailableQty { get; set; }
    public decimal MinStockLevel { get; set; }
    public decimal UnitPrice { get; set; }
    public string? Supplier { get; set; }
    public string? StorageLocation { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Computed
    public bool IsLowStock => AvailableQty <= MinStockLevel && MinStockLevel > 0;
}

public class StockMovement
{
    public int Id { get; set; }
    public int MaterialId { get; set; }
    public int? ProjectId { get; set; }
    public string MovementType { get; set; } = "IN";
    public decimal Quantity { get; set; }
    public string? Notes { get; set; }
    public int? MovedBy { get; set; }
    public DateTime CreatedAt { get; set; }

    // Joined
    public string? MaterialName { get; set; }
    public string? ProjectName { get; set; }
    public string? MovedByName { get; set; }
}

public class MaterialRequest
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public int ProjectId { get; set; }
    public int MaterialId { get; set; }
    public decimal RequestedQty { get; set; }
    public decimal? IssuedQty { get; set; }
    public string? Reason { get; set; }
    public string Status { get; set; } = "PENDING";
    public int RequestedBy { get; set; }
    public int? ReviewedBy { get; set; }
    public string? ReviewRemarks { get; set; }
    public DateTime? IssuedDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Joined
    public string? MaterialName { get; set; }
    public string? MaterialCode { get; set; }
    public string? Unit { get; set; }
    public string? ProjectName { get; set; }
    public string? RequestedByName { get; set; }
    public string? ReviewedByName { get; set; }
}
