namespace SiteSync.API.Models;

public class Expense
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public int? ProjectId { get; set; }
    public string Category { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime Date { get; set; }
    public string? PaymentMethod { get; set; }
    public string? Description { get; set; }
    public string? ReceiptUrl { get; set; }
    public string ApprovalStatus { get; set; } = "APPROVED";
    public int? AddedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Joined
    public string? ProjectName { get; set; }
    public string? AddedByName { get; set; }
}
