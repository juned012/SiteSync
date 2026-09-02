using System.ComponentModel.DataAnnotations;

namespace SiteSync.API.DTOs.Expenses;

public class CreateExpenseDto
{
    public int? ProjectId { get; set; }

    [Required]
    public string Category { get; set; } = string.Empty;

    [Required, Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }

    [Required]
    public DateTime Date { get; set; }

    public string? PaymentMethod { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }
}

public class UpdateExpenseDto : CreateExpenseDto
{
    public string ApprovalStatus { get; set; } = "APPROVED";
}

public class ExpenseResponseDto
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public int? ProjectId { get; set; }
    public string? ProjectName { get; set; }
    public string Category { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime Date { get; set; }
    public string? PaymentMethod { get; set; }
    public string? Description { get; set; }
    public string? ReceiptUrl { get; set; }
    public string ApprovalStatus { get; set; } = string.Empty;
    public int? AddedBy { get; set; }
    public string? AddedByName { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ExpenseFilterDto
{
    public int? ProjectId { get; set; }
    public string? Category { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public class ExpenseSummaryDto
{
    public decimal TotalExpenses { get; set; }
    public decimal MonthlyExpenses { get; set; }
    public List<CategoryExpenseDto> ByCategory { get; set; } = new();
}

public class CategoryExpenseDto
{
    public string Category { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int Count { get; set; }
}
