using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.Common.Caching;
using SiteSync.API.Common.Security;
using SiteSync.API.DTOs.Attendance;
using SiteSync.API.Mappers;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Services;

public interface IAttendanceService
{
    Task<(IEnumerable<AttendanceResponseDto> Items, int Total)> GetAllAsync(AttendanceFilterDto filter, ICurrentUserService currentUser);
    Task MarkAsync(MarkAttendanceDto dto, ICurrentUserService currentUser);
    Task<int> BulkMarkAsync(BulkAttendanceDto dto, ICurrentUserService currentUser);
    Task<AttendanceSummaryDto> GetSummaryAsync(int userId, DateTime startDate, DateTime endDate, ICurrentUserService currentUser);
    Task<AttendanceSummaryDto> GetMySummaryAsync(ICurrentUserService currentUser);
}

public class AttendanceService : IAttendanceService
{
    private readonly IAttendanceRepository _attendance;
    private readonly IUserRepository _users;
    private readonly IAuditLogRepository _audit;
    private readonly ISubscriptionEnforcementService _enforcement;
    private readonly ICacheService _cache;

    public AttendanceService(
        IAttendanceRepository attendance,
        IUserRepository users,
        IAuditLogRepository audit,
        ISubscriptionEnforcementService enforcement,
        ICacheService cache)
    {
        _attendance = attendance;
        _users = users;
        _audit = audit;
        _enforcement = enforcement;
        _cache = cache;
    }

    public async Task<(IEnumerable<AttendanceResponseDto> Items, int Total)> GetAllAsync(AttendanceFilterDto filter, ICurrentUserService currentUser)
    {
        if (!currentUser.OrgId.HasValue && !currentUser.IsSuperAdmin)
            throw new BadRequestException("No organization context");

        var targetOrgId = currentUser.OrgId ?? 0;
        if (currentUser.IsSuperAdmin && filter.UserId.HasValue)
        {
            var targetUser = await _users.GetByIdAsync(filter.UserId.Value);
            if (targetUser?.OrgId != null) targetOrgId = targetUser.OrgId.Value;
        }

        // Labour can only view their own attendance
        if (currentUser.IsLabour)
            filter.UserId = currentUser.UserId;

        var filterHash = CacheFilterHelper.GetFilterHash(filter);
        var cacheKey = CacheKeys.Attendance.List(targetOrgId, filter.UserId, filterHash);

        var cached = await _cache.GetOrCreateAsync(
            cacheKey,
            async () =>
            {
                var items = (await _attendance.GetByFilterAsync(targetOrgId, filter)).Select(AttendanceMapper.ToResponse).ToList();
                var total = await _attendance.GetCountAsync(targetOrgId, filter);
                return (Items: items, Total: total);
            },
            CacheDurations.Operational,
            CacheDurations.OperationalSliding);

        return (cached.Items, cached.Total);
    }

    public async Task<AttendanceSummaryDto> GetSummaryAsync(int userId, DateTime startDate, DateTime endDate, ICurrentUserService currentUser)
    {
        int orgId;
        if (currentUser.OrgId.HasValue)
        {
            orgId = currentUser.OrgId.Value;
        }
        else
        {
            var targetUser = await _users.GetByIdAsync(userId)
                ?? throw new NotFoundException("User", userId);
            orgId = targetUser.OrgId ?? throw new BadRequestException("User has no organization context");
        }

        if (currentUser.IsLabour && userId != currentUser.UserId)
            throw new ForbiddenException("You can only view your own attendance");

        var cacheKey = CacheKeys.Attendance.Summary(orgId, userId, startDate, endDate);
        return await _cache.GetOrCreateAsync(
            cacheKey,
            async () => await _attendance.GetSummaryAsync(orgId, userId, startDate, endDate),
            CacheDurations.Operational,
            CacheDurations.OperationalSliding);
    }

    public async Task MarkAsync(MarkAttendanceDto dto, ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceFeatureAccessAsync(orgId, "attendance");
        }

        var record = new AttendanceRecord
        {
            OrgId = orgId,
            UserId = dto.UserId,
            ProjectId = dto.ProjectId,
            Date = dto.Date.Date,
            Status = dto.Status,
            HoursWorked = dto.HoursWorked,
            MarkedBy = currentUser.UserId,
            Notes = dto.Notes
        };

        await _attendance.UpsertAsync(record);
        _cache.RemoveByPrefix(CacheKeys.Attendance.OrgPrefix(orgId));
        _cache.Remove(CacheKeys.Dashboard.Admin(orgId));

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = orgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Created,
            Entity = "Attendance",
            Details = AuditPayloadBuilder.Build(
                summary: $"Marked {dto.Status} for user #{dto.UserId} on {dto.Date:yyyy-MM-dd} ({dto.HoursWorked} hrs)",
                payload: dto
            )
        });
    }

    public async Task<int> BulkMarkAsync(BulkAttendanceDto dto, ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceFeatureAccessAsync(orgId, "attendance");
        }

        var records = dto.Entries.Select(e => new AttendanceRecord
        {
            OrgId = orgId,
            UserId = e.UserId,
            ProjectId = dto.ProjectId,
            Date = dto.Date.Date,
            Status = e.Status,
            HoursWorked = e.HoursWorked,
            MarkedBy = currentUser.UserId,
            Notes = e.Notes
        });

        var count = await _attendance.BulkUpsertAsync(records);
        _cache.RemoveByPrefix(CacheKeys.Attendance.OrgPrefix(orgId));
        _cache.Remove(CacheKeys.Dashboard.Admin(orgId));

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = orgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Created,
            Entity = "Attendance",
            Details = AuditPayloadBuilder.Build(
                summary: $"Bulk marked attendance for {count} workers on {dto.Date:yyyy-MM-dd} (Project #{dto.ProjectId})",
                payload: dto
            )
        });

        return count;
    }

    public async Task<AttendanceSummaryDto> GetMySummaryAsync(ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);

        var now = DateTime.UtcNow;
        var start = new DateTime(now.Year, now.Month, 1);
        var end = start.AddMonths(1).AddDays(-1);
        return await _attendance.GetSummaryAsync(orgId, currentUser.UserId, start, end);
    }
}
