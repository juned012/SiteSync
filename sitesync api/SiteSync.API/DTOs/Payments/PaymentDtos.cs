using System.ComponentModel.DataAnnotations;

namespace SiteSync.API.DTOs.Payments;

public class CreatePaymentDto
{
    [Required]
    public int UserId { get; set; }

    public int? ProjectId { get; set; }

    [Required, Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }

    [Required]
    public DateTime PaymentDate { get; set; }

    [Required]
    public string PaymentType { get; set; } = "DAILY";

    public string? PaymentMethod { get; set; }

    [MaxLength(100)]
    public string? ReferenceNumber { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }
}

public class PaymentResponseDto
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public int UserId { get; set; }
    public string? UserName { get; set; }
    public int? ProjectId { get; set; }
    public string? ProjectName { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentType { get; set; } = string.Empty;
    public string? PaymentMethod { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
    public int? PaidBy { get; set; }
    public string? PaidByName { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class PaymentFilterDto
{
    public int? UserId { get; set; }
    public int? ProjectId { get; set; }
    public string? PaymentType { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public class WageSummaryDto
{
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public decimal DailyWage { get; set; }
    public int DaysWorked { get; set; }
    public int HalfDays { get; set; }
    public decimal TotalEarned { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal AdvancePaid { get; set; }
    public decimal PendingAmount { get; set; }
}
