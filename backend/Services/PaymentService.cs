using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.Common.Security;
using SiteSync.API.DTOs.Payments;
using SiteSync.API.Mappers;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Services;

public interface IPaymentService
{
    Task<(IEnumerable<PaymentResponseDto> Items, int Total)> GetAllAsync(PaymentFilterDto filter, ICurrentUserService currentUser);
    Task<PaymentResponseDto> CreateAsync(CreatePaymentDto dto, ICurrentUserService currentUser);
    Task DeleteAsync(int id, ICurrentUserService currentUser);
    Task<IEnumerable<WageSummaryDto>> GetWageSummaryAsync(DateTime startDate, DateTime endDate, int? projectId, ICurrentUserService currentUser);
    Task<(IEnumerable<PaymentResponseDto> Items, int Total)> GetMyPaymentsAsync(PaymentFilterDto filter, ICurrentUserService currentUser);
}

public class PaymentService : IPaymentService
{
    private readonly IPaymentRepository _payments;
    private readonly INotificationRepository _notifications;
    private readonly IAuditLogRepository _audit;
    private readonly ISubscriptionEnforcementService _enforcement;

    public PaymentService(
        IPaymentRepository payments,
        INotificationRepository notifications,
        IAuditLogRepository audit,
        ISubscriptionEnforcementService enforcement)
    {
        _payments = payments;
        _notifications = notifications;
        _audit = audit;
        _enforcement = enforcement;
    }

    public async Task<(IEnumerable<PaymentResponseDto> Items, int Total)> GetAllAsync(PaymentFilterDto filter, ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);

        // Labour can only see their own payments
        if (currentUser.IsLabour)
            filter.UserId = currentUser.UserId;

        var items = await _payments.GetByFilterAsync(orgId, filter);
        var total = await _payments.GetCountAsync(orgId, filter);
        return (items.Select(PaymentMapper.ToResponse), total);
    }

    public async Task<PaymentResponseDto> CreateAsync(CreatePaymentDto dto, ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceFeatureAccessAsync(orgId, "payments");
        }

        var payment = new Payment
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
            PaidBy = currentUser.UserId
        };

        var id = await _payments.CreateAsync(payment);

        // Notify the paid user
        await _notifications.CreateAsync(new Notification
        {
            OrgId = orgId,
            UserId = dto.UserId,
            Title = "Payment Received",
            Message = $"₹{dto.Amount:N2} has been paid to you ({dto.PaymentType})",
            Type = AppConstants.NotificationType.PaymentUpdate,
            ReferenceEntity = "Payment",
            ReferenceId = id
        });

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = orgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Created,
            Entity = "Payments",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Disbursed payment ₹{dto.Amount:N2} ({dto.PaymentType}) to worker #{dto.UserId}",
                payload: dto
            )
        });

        var created = await _payments.GetByIdAsync(id);
        return PaymentMapper.ToResponse(created!);
    }

    public async Task DeleteAsync(int id, ICurrentUserService currentUser)
    {
        var payment = await _payments.GetByIdAsync(id) ?? throw new NotFoundException("Payment", id);

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceActiveSubscriptionAsync(payment.OrgId);
        }

        await _payments.DeleteAsync(id);

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = currentUser.OrgId ?? payment.OrgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Deleted,
            Entity = "Payments",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Deleted payment record ₹{payment.Amount:N2} for user #{payment.UserId}",
                previousState: payment
            )
        });
    }

    public async Task<IEnumerable<WageSummaryDto>> GetWageSummaryAsync(DateTime startDate, DateTime endDate, int? projectId, ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);
        var summary = await _payments.GetWageSummaryAsync(orgId, startDate, endDate, projectId);

        return summary.Select(w =>
        {
            w.TotalEarned = (w.DaysWorked * w.DailyWage) + (w.HalfDays * w.DailyWage * 0.5m);
            w.PendingAmount = w.TotalEarned - w.TotalPaid;
            return w;
        });
    }

    public async Task<(IEnumerable<PaymentResponseDto> Items, int Total)> GetMyPaymentsAsync(PaymentFilterDto filter, ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);
        filter.UserId = currentUser.UserId;

        var items = await _payments.GetByFilterAsync(orgId, filter);
        var total = await _payments.GetCountAsync(orgId, filter);
        return (items.Select(PaymentMapper.ToResponse), total);
    }
}
