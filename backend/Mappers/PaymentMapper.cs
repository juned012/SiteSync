using SiteSync.API.DTOs.Payments;
using SiteSync.API.Models;

namespace SiteSync.API.Mappers;

public static class PaymentMapper
{
    public static PaymentResponseDto ToResponse(Payment p) => new()
    {
        Id = p.Id,
        OrgId = p.OrgId,
        UserId = p.UserId,
        UserName = p.UserName,
        ProjectId = p.ProjectId,
        ProjectName = p.ProjectName,
        Amount = p.Amount,
        PaymentDate = p.PaymentDate,
        PaymentType = p.PaymentType,
        PaymentMethod = p.PaymentMethod,
        ReferenceNumber = p.ReferenceNumber,
        Notes = p.Notes,
        PaidBy = p.PaidBy,
        PaidByName = p.PaidByName,
        CreatedAt = p.CreatedAt
    };

    public static Payment ToEntity(CreatePaymentDto dto, int orgId, int? paidBy = null) => new()
    {
        OrgId = orgId,
        UserId = dto.UserId,
        ProjectId = dto.ProjectId,
        Amount = dto.Amount,
        PaymentDate = dto.PaymentDate,
        PaymentType = dto.PaymentType,
        PaymentMethod = dto.PaymentMethod,
        ReferenceNumber = dto.ReferenceNumber,
        Notes = dto.Notes,
        PaidBy = paidBy
    };
}
