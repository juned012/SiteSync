using SiteSync.API.DTOs.Expenses;
using SiteSync.API.Models;

namespace SiteSync.API.Mappers;

public static class ExpenseMapper
{
    public static ExpenseResponseDto ToResponse(Expense e) => new()
    {
        Id = e.Id,
        OrgId = e.OrgId,
        ProjectId = e.ProjectId,
        ProjectName = e.ProjectName,
        Category = e.Category,
        Amount = e.Amount,
        Date = e.Date,
        PaymentMethod = e.PaymentMethod,
        Description = e.Description,
        ReceiptUrl = e.ReceiptUrl,
        ApprovalStatus = e.ApprovalStatus,
        AddedBy = e.AddedBy,
        AddedByName = e.AddedByName,
        CreatedAt = e.CreatedAt
    };

    public static Expense ToEntity(CreateExpenseDto dto, int orgId, int? addedBy = null) => new()
    {
        OrgId = orgId,
        ProjectId = dto.ProjectId,
        Category = dto.Category,
        Amount = dto.Amount,
        Date = dto.Date,
        PaymentMethod = dto.PaymentMethod,
        Description = dto.Description,
        ApprovalStatus = "APPROVED",
        AddedBy = addedBy
    };
}
