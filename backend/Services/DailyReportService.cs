using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.Common.Caching;
using SiteSync.API.Common.Security;
using SiteSync.API.DTOs.Reports;
using SiteSync.API.Mappers;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Services;

public interface IDailyReportService
{
    Task<(IEnumerable<DailyReportResponseDto> Items, int Total)> GetAllAsync(DailyReportFilterDto filter, ICurrentUserService currentUser);
    Task<DailyReportResponseDto> GetByIdAsync(int id);
    Task<DailyReportResponseDto> CreateAsync(CreateDailyReportDto dto, ICurrentUserService currentUser);
    Task UpdateAsync(int id, UpdateDailyReportDto dto, ICurrentUserService currentUser);
    Task DeleteAsync(int id, ICurrentUserService currentUser);
}

public class DailyReportService : IDailyReportService
{
    private readonly IDailyReportRepository _reports;
    private readonly IAuditLogRepository _audit;
    private readonly ISubscriptionEnforcementService _enforcement;
    private readonly ICacheService _cache;

    public DailyReportService(
        IDailyReportRepository reports,
        IAuditLogRepository audit,
        ISubscriptionEnforcementService enforcement,
        ICacheService cache)
    {
        _reports = reports;
        _audit = audit;
        _enforcement = enforcement;
        _cache = cache;
    }

    public async Task<(IEnumerable<DailyReportResponseDto> Items, int Total)> GetAllAsync(DailyReportFilterDto filter, ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);
        var filterHash = CacheFilterHelper.GetFilterHash(filter);
        var cacheKey = CacheKeys.DailyReports.List(orgId, filterHash);

        var cached = await _cache.GetOrCreateAsync(
            cacheKey,
            async () =>
            {
                var items = (await _reports.GetByFilterAsync(orgId, filter)).Select(DailyReportMapper.ToResponse).ToList();
                var total = await _reports.GetCountAsync(orgId, filter);
                return (Items: items, Total: total);
            },
            CacheDurations.Operational,
            CacheDurations.OperationalSliding);

        return (cached.Items, cached.Total);
    }

    public async Task<DailyReportResponseDto> GetByIdAsync(int id)
    {
        var cacheKey = CacheKeys.DailyReports.ById(id);
        var report = await _cache.GetOrCreateAsync(
            cacheKey,
            async () => await _reports.GetByIdAsync(id),
            CacheDurations.Operational,
            CacheDurations.OperationalSliding) ?? throw new NotFoundException("DailyReport", id);

        return DailyReportMapper.ToResponse(report);
    }

    public async Task<DailyReportResponseDto> CreateAsync(CreateDailyReportDto dto, ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceFeatureAccessAsync(orgId, "reports");
        }

        var report = new DailyReport
        {
            OrgId = orgId,
            ProjectId = dto.ProjectId,
            ReportDate = dto.ReportDate,
            WorkCompleted = dto.WorkCompleted,
            WorkInProgress = dto.WorkInProgress,
            LabourCount = dto.LabourCount,
            AttendanceSummary = dto.AttendanceSummary,
            MaterialsUsed = dto.MaterialsUsed,
            Issues = dto.Issues,
            Delays = dto.Delays,
            Weather = dto.Weather,
            PlannedWork = dto.PlannedWork,
            SubmittedBy = currentUser.UserId
        };
        var id = await _reports.CreateAsync(report);

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = orgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Created,
            Entity = "DailyReports",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Submitted daily progress report for project #{dto.ProjectId} ({dto.ReportDate:yyyy-MM-dd})",
                payload: dto
            )
        });

        _cache.RemoveByPrefix(CacheKeys.DailyReports.OrgPrefix(orgId));

        var created = await _reports.GetByIdAsync(id);
        return DailyReportMapper.ToResponse(created!);
    }

    public async Task UpdateAsync(int id, UpdateDailyReportDto dto, ICurrentUserService currentUser)
    {
        var report = await _reports.GetByIdAsync(id) ?? throw new NotFoundException("DailyReport", id);

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceActiveSubscriptionAsync(currentUser.OrgId ?? report.OrgId);
        }

        var diffs = new Dictionary<string, object>();
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "WorkCompleted", report.WorkCompleted, dto.WorkCompleted);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "WorkInProgress", report.WorkInProgress, dto.WorkInProgress);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "LabourCount", report.LabourCount, dto.LabourCount);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Weather", report.Weather, dto.Weather);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Issues", report.Issues, dto.Issues);

        report.WorkCompleted = dto.WorkCompleted;
        report.WorkInProgress = dto.WorkInProgress;
        report.LabourCount = dto.LabourCount;
        report.AttendanceSummary = dto.AttendanceSummary;
        report.MaterialsUsed = dto.MaterialsUsed;
        report.Issues = dto.Issues;
        report.Delays = dto.Delays;
        report.Weather = dto.Weather;
        report.PlannedWork = dto.PlannedWork;

        await _reports.UpdateAsync(report);
        _cache.Remove(CacheKeys.DailyReports.ById(id));
        _cache.RemoveByPrefix(CacheKeys.DailyReports.OrgPrefix(report.OrgId));

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = currentUser.OrgId ?? report.OrgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Updated,
            Entity = "DailyReports",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Updated daily report #{id} (Project #{report.ProjectId})",
                payload: dto,
                diffs: diffs
            )
        });
    }

    public async Task DeleteAsync(int id, ICurrentUserService currentUser)
    {
        var report = await _reports.GetByIdAsync(id) ?? throw new NotFoundException("DailyReport", id);

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceActiveSubscriptionAsync(currentUser.OrgId ?? report.OrgId);
        }

        await _reports.DeleteAsync(id);
        _cache.Remove(CacheKeys.DailyReports.ById(id));
        _cache.RemoveByPrefix(CacheKeys.DailyReports.OrgPrefix(report.OrgId));

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = currentUser.OrgId ?? report.OrgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Deleted,
            Entity = "DailyReports",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Deleted daily report #{id} for {report.ReportDate:yyyy-MM-dd}",
                previousState: report
            )
        });
    }
}
