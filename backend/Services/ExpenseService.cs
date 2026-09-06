using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.Common.Caching;
using SiteSync.API.Common.Security;
using SiteSync.API.DTOs.Expenses;
using SiteSync.API.Mappers;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Services;

public interface IExpenseService
{
    Task<(IEnumerable<ExpenseResponseDto> Items, int Total)> GetAllAsync(ExpenseFilterDto filter, ICurrentUserService currentUser);
    Task<ExpenseResponseDto> GetByIdAsync(int id, ICurrentUserService currentUser);
    Task<ExpenseResponseDto> CreateAsync(CreateExpenseDto dto, ICurrentUserService currentUser);
    Task UpdateAsync(int id, UpdateExpenseDto dto, ICurrentUserService currentUser);
    Task DeleteAsync(int id, ICurrentUserService currentUser);
    Task<ExpenseSummaryDto> GetSummaryAsync(int? projectId, ICurrentUserService currentUser);
}

public class ExpenseService : IExpenseService
{
    private readonly IExpenseRepository _expenses;
    private readonly IAuditLogRepository _audit;
    private readonly ISubscriptionEnforcementService _enforcement;
    private readonly ICacheService _cache;

    public ExpenseService(
        IExpenseRepository expenses,
        IAuditLogRepository audit,
        ISubscriptionEnforcementService enforcement,
        ICacheService cache)
    {
        _expenses = expenses;
        _audit = audit;
        _enforcement = enforcement;
        _cache = cache;
    }

    public async Task<(IEnumerable<ExpenseResponseDto> Items, int Total)> GetAllAsync(ExpenseFilterDto filter, ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);
        var cacheKey = CacheKeys.Expenses.List(orgId, CacheFilterHelper.ComputeHash(filter));

        return await _cache.GetOrCreateAsync(
            cacheKey,
            async () =>
            {
                var items = await _expenses.GetByFilterAsync(orgId, filter);
                var total = await _expenses.GetCountAsync(orgId, filter);
                return (items.Select(ExpenseMapper.ToResponse), total);
            },
            CacheDurations.Operational,
            CacheDurations.OperationalSliding
        );
    }

    public async Task<ExpenseResponseDto> GetByIdAsync(int id, ICurrentUserService currentUser)
    {
        var cacheKey = CacheKeys.Expenses.ById(id);
        var expense = await _cache.GetOrCreateAsync(
            cacheKey,
            async () => await _expenses.GetByIdAsync(id),
            CacheDurations.Operational,
            CacheDurations.OperationalSliding
        ) ?? throw new NotFoundException("Expense", id);

        ResourceGuard.EnsureOrgAccess(expense.OrgId, currentUser, "expense");

        return ExpenseMapper.ToResponse(expense);
    }

    public async Task<ExpenseResponseDto> CreateAsync(CreateExpenseDto dto, ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceFeatureAccessAsync(orgId, "expenses");
        }

        var expense = new Expense
        {
            OrgId = orgId,
            ProjectId = dto.ProjectId,
            Category = dto.Category,
            Amount = dto.Amount,
            Date = dto.Date,
            PaymentMethod = dto.PaymentMethod,
            Description = dto.Description,
            ApprovalStatus = AppConstants.ApprovalStatus.Approved,
            AddedBy = currentUser.UserId
        };

        var id = await _expenses.CreateAsync(expense);

        // Invalidate expense list & summary caches and admin dashboard
        _cache.RemoveByPrefix(CacheKeys.Expenses.OrgPrefix(orgId));
        _cache.Remove(CacheKeys.Dashboard.Admin(orgId));

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = orgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Created,
            Entity = "Expenses",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Recorded expense ₹{dto.Amount:N2} for {dto.Category} on project #{dto.ProjectId}",
                payload: dto
            )
        });

        var created = await _expenses.GetByIdAsync(id);
        return ExpenseMapper.ToResponse(created!);
    }

    public async Task UpdateAsync(int id, UpdateExpenseDto dto, ICurrentUserService currentUser)
    {
        var expense = await _expenses.GetByIdAsync(id) ?? throw new NotFoundException("Expense", id);
        ResourceGuard.EnsureOrgAccess(expense.OrgId, currentUser, "expense");

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceActiveSubscriptionAsync(expense.OrgId);
        }

        var diffs = new Dictionary<string, object>();
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "ProjectId", expense.ProjectId, dto.ProjectId);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Category", expense.Category, dto.Category);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Amount", expense.Amount, dto.Amount);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Date", expense.Date, dto.Date);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "PaymentMethod", expense.PaymentMethod, dto.PaymentMethod);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Description", expense.Description, dto.Description);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "ApprovalStatus", expense.ApprovalStatus, dto.ApprovalStatus);

        expense.ProjectId = dto.ProjectId;
        expense.Category = dto.Category;
        expense.Amount = dto.Amount;
        expense.Date = dto.Date;
        expense.PaymentMethod = dto.PaymentMethod;
        expense.Description = dto.Description;
        expense.ApprovalStatus = dto.ApprovalStatus;

        await _expenses.UpdateAsync(expense);

        // Invalidate cache
        _cache.Remove(CacheKeys.Expenses.ById(id));
        _cache.RemoveByPrefix(CacheKeys.Expenses.OrgPrefix(expense.OrgId));
        _cache.Remove(CacheKeys.Dashboard.Admin(expense.OrgId));

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = currentUser.OrgId ?? expense.OrgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Updated,
            Entity = "Expenses",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Updated expense ₹{dto.Amount:N2} ({dto.Category})",
                payload: dto,
                diffs: diffs
            )
        });
    }

    public async Task DeleteAsync(int id, ICurrentUserService currentUser)
    {
        var expense = await _expenses.GetByIdAsync(id) ?? throw new NotFoundException("Expense", id);
        ResourceGuard.EnsureOrgAccess(expense.OrgId, currentUser, "expense");

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceActiveSubscriptionAsync(expense.OrgId);
        }

        await _expenses.DeleteAsync(id);

        // Invalidate cache
        _cache.Remove(CacheKeys.Expenses.ById(id));
        _cache.RemoveByPrefix(CacheKeys.Expenses.OrgPrefix(expense.OrgId));
        _cache.Remove(CacheKeys.Dashboard.Admin(expense.OrgId));

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = currentUser.OrgId ?? expense.OrgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Deleted,
            Entity = "Expenses",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Deleted expense ₹{expense.Amount:N2} for {expense.Category}",
                previousState: expense
            )
        });
    }

    public async Task<ExpenseSummaryDto> GetSummaryAsync(int? projectId, ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);
        var cacheKey = CacheKeys.Expenses.Summary(orgId, projectId);

        return await _cache.GetOrCreateAsync(
            cacheKey,
            async () => await _expenses.GetSummaryAsync(orgId, projectId),
            CacheDurations.Operational,
            CacheDurations.OperationalSliding
        );
    }
}

