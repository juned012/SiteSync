namespace SiteSync.API.Models;

public class Payment
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public int UserId { get; set; }
    public int? ProjectId { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentType { get; set; } = "DAILY";
    public string? PaymentMethod { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
    public int? PaidBy { get; set; }
    public DateTime CreatedAt { get; set; }

    // Joined
    public string? UserName { get; set; }
    public string? ProjectName { get; set; }
    public string? PaidByName { get; set; }
}
