using System.ComponentModel.DataAnnotations;

namespace SiteSync.API.DTOs.Materials;

public class CreateMaterialDto
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? MaterialCode { get; set; }

    [MaxLength(50)]
    public string? Category { get; set; }

    [MaxLength(30)]
    public string Unit { get; set; } = "KG";

    [Range(0, double.MaxValue)]
    public decimal AvailableQty { get; set; }

    [Range(0, double.MaxValue)]
    public decimal MinStockLevel { get; set; }

    [Range(0, double.MaxValue)]
    public decimal UnitPrice { get; set; }

    [MaxLength(200)]
    public string? Supplier { get; set; }

    [MaxLength(200)]
    public string? StorageLocation { get; set; }
}

public class UpdateMaterialDto : CreateMaterialDto
{
    public bool IsActive { get; set; } = true;
}

public class StockMovementDto
{
    [Required]
    public int MaterialId { get; set; }

    public int? ProjectId { get; set; }

    [Required]
    public string MovementType { get; set; } = "IN";

    [Required, Range(0.01, double.MaxValue)]
    public decimal Quantity { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }
}

public class MaterialResponseDto
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? MaterialCode { get; set; }
    public string? Category { get; set; }
    public string Unit { get; set; } = string.Empty;
    public decimal AvailableQty { get; set; }
    public decimal MinStockLevel { get; set; }
    public decimal UnitPrice { get; set; }
    public string? Supplier { get; set; }
    public string? StorageLocation { get; set; }
    public bool IsActive { get; set; }
    public bool IsLowStock { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class StockMovementResponseDto
{
    public int Id { get; set; }
    public int MaterialId { get; set; }
    public string? MaterialName { get; set; }
    public int? ProjectId { get; set; }
    public string? ProjectName { get; set; }
    public string MovementType { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string? Notes { get; set; }
    public int? MovedBy { get; set; }
    public string? MovedByName { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateMaterialRequestDto
{
    [Required]
    public int ProjectId { get; set; }

    [Required]
    public int MaterialId { get; set; }

    [Required, Range(0.01, double.MaxValue)]
    public decimal RequestedQty { get; set; }

    [MaxLength(500)]
    public string? Reason { get; set; }
}

public class UpdateMaterialRequestDto : CreateMaterialRequestDto { }

public class ReviewMaterialRequestDto
{
    [Required]
    public string Status { get; set; } = string.Empty;

    [Range(0, double.MaxValue)]
    public decimal? IssuedQty { get; set; }

    [MaxLength(500)]
    public string? ReviewRemarks { get; set; }
}

public class MaterialRequestResponseDto
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public int ProjectId { get; set; }
    public string? ProjectName { get; set; }
    public int MaterialId { get; set; }
    public string? MaterialName { get; set; }
    public string? MaterialCode { get; set; }
    public string? Unit { get; set; }
    public decimal RequestedQty { get; set; }
    public decimal? IssuedQty { get; set; }
    public string? Reason { get; set; }
    public string Status { get; set; } = string.Empty;
    public int RequestedBy { get; set; }
    public string? RequestedByName { get; set; }
    public int? ReviewedBy { get; set; }
    public string? ReviewedByName { get; set; }
    public string? ReviewRemarks { get; set; }
    public DateTime? IssuedDate { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class MaterialFilterDto
{
    public string? Category { get; set; }
    public bool? IsActive { get; set; }
    public bool? LowStock { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public class MaterialRequestFilterDto
{
    public int? ProjectId { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}
