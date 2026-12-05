using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.Common.Caching;
using SiteSync.API.Common.Security;
using SiteSync.API.DTOs.Attendance;
using SiteSync.API.DTOs.Expenses;
using SiteSync.API.DTOs.Materials;
using SiteSync.API.DTOs.Projects;
using SiteSync.API.DTOs.Reports;
using SiteSync.API.Mappers;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Services;

public interface IReportService
{
    Task<(IEnumerable<DailyReportResponseDto> Items, int Total)> GetDailyReportsAsync(DailyReportFilterDto filter, ICurrentUserService currentUser);
    Task<DailyReportResponseDto> GetDailyReportByIdAsync(int id, ICurrentUserService currentUser);
    Task<DailyReportResponseDto> CreateDailyReportAsync(CreateDailyReportDto dto, ICurrentUserService currentUser);
    Task<DailyReportResponseDto> UpdateDailyReportAsync(int id, UpdateDailyReportDto dto, ICurrentUserService currentUser);
    Task DeleteDailyReportAsync(int id, ICurrentUserService currentUser);
    Task<ReportSummaryResponseDto> GetSummaryAsync(ReportSummaryFilterDto filter, ICurrentUserService currentUser);
}

public class ReportService : IReportService
{
    private readonly IDailyReportRepository _reports;
    private readonly IProjectService _projectService;
    private readonly IPaymentService _paymentService;
    private readonly IExpenseService _expenseService;
    private readonly IAttendanceService _attendanceService;
    private readonly IMaterialService _materialService;
    private readonly IAuditLogRepository _audit;
    private readonly ISubscriptionEnforcementService _enforcement;
    private readonly ICacheService _cache;

    public ReportService(
        IDailyReportRepository reports,
        IProjectService projectService,
        IPaymentService paymentService,
        IExpenseService expenseService,
        IAttendanceService attendanceService,
        IMaterialService materialService,
        IAuditLogRepository audit,
        ISubscriptionEnforcementService enforcement,
        ICacheService cache)
    {
        _reports = reports;
        _projectService = projectService;
        _paymentService = paymentService;
        _expenseService = expenseService;
        _attendanceService = attendanceService;
        _materialService = materialService;
        _audit = audit;
        _enforcement = enforcement;
        _cache = cache;
    }

    public async Task<(IEnumerable<DailyReportResponseDto> Items, int Total)> GetDailyReportsAsync(DailyReportFilterDto filter, ICurrentUserService currentUser)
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

    public async Task<DailyReportResponseDto> GetDailyReportByIdAsync(int id, ICurrentUserService currentUser)
    {
        var cacheKey = CacheKeys.DailyReports.ById(id);
        var report = await _cache.GetOrCreateAsync(
            cacheKey,
            async () => await _reports.GetByIdAsync(id),
            CacheDurations.Operational,
            CacheDurations.OperationalSliding) ?? throw new NotFoundException("DailyReport", id);

        ResourceGuard.EnsureOrgAccess(report.OrgId, currentUser, "DailyReport");
        return DailyReportMapper.ToResponse(report);
    }

    public async Task<DailyReportResponseDto> CreateDailyReportAsync(CreateDailyReportDto dto, ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceFeatureAccessAsync(orgId, "reports");
        }

        var report = DailyReportMapper.ToEntity(dto, orgId, currentUser.UserId);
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

    public async Task<DailyReportResponseDto> UpdateDailyReportAsync(int id, UpdateDailyReportDto dto, ICurrentUserService currentUser)
    {
        var report = await _reports.GetByIdAsync(id) ?? throw new NotFoundException("DailyReport", id);
        ResourceGuard.EnsureOrgAccess(report.OrgId, currentUser, "DailyReport");
        ResourceGuard.EnsureSelfOrManager(report.SubmittedBy, currentUser, "edit this daily report");

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceFeatureAccessAsync(report.OrgId, "reports");
        }

        var diffs = new Dictionary<string, object>();
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "ProjectId", report.ProjectId, dto.ProjectId);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "ReportDate", report.ReportDate.Date, dto.ReportDate.Date);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "WorkCompleted", report.WorkCompleted, dto.WorkCompleted);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "WorkInProgress", report.WorkInProgress, dto.WorkInProgress);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "LabourCount", report.LabourCount, dto.LabourCount);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "AttendanceSummary", report.AttendanceSummary, dto.AttendanceSummary);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "MaterialsUsed", report.MaterialsUsed, dto.MaterialsUsed);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Weather", report.Weather, dto.Weather);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Issues", report.Issues, dto.Issues);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Delays", report.Delays, dto.Delays);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "PlannedWork", report.PlannedWork, dto.PlannedWork);

        report.ProjectId = dto.ProjectId;
        report.ReportDate = dto.ReportDate;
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

        var updated = await _reports.GetByIdAsync(id);
        return DailyReportMapper.ToResponse(updated!);
    }

    public async Task DeleteDailyReportAsync(int id, ICurrentUserService currentUser)
    {
        var report = await _reports.GetByIdAsync(id) ?? throw new NotFoundException("DailyReport", id);
        ResourceGuard.EnsureOrgAccess(report.OrgId, currentUser, "DailyReport");

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceFeatureAccessAsync(report.OrgId, "reports");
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

    public async Task<ReportSummaryResponseDto> GetSummaryAsync(ReportSummaryFilterDto filter, ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceFeatureAccessAsync(orgId, "analytics");
        }

        var reportType = filter.Type?.Trim().ToLowerInvariant() ?? "projects";
        var search = filter.Search?.Trim();
        var startDate = filter.StartDate ?? new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var endDate = filter.EndDate ?? DateTime.UtcNow;

        switch (reportType)
        {
            case "projects":
            {
                var (items, _) = await _projectService.GetAllAsync(new ProjectFilterDto
                {
                    Search = search,
                    Page = 1,
                    PageSize = 200
                }, currentUser);

                var filtered = items
                    .Where(p => !filter.ProjectId.HasValue || p.Id == filter.ProjectId.Value)
                    .ToList();

                return new ReportSummaryResponseDto
                {
                    Type = "projects",
                    Data = filtered,
                    TotalCount = filtered.Count
                };
            }

            case "wages":
            {
                var wages = (await _paymentService.GetWageSummaryAsync(startDate, endDate, filter.ProjectId, currentUser)).ToList();
                if (!string.IsNullOrWhiteSpace(search))
                {
                    wages = wages
                        .Where(w => (w.UserName ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase))
                        .ToList();
                }

                return new ReportSummaryResponseDto
                {
                    Type = "wages",
                    Data = wages,
                    TotalCount = wages.Count
                };
            }

            case "expenses":
            {
                var (items, _) = await _expenseService.GetAllAsync(new ExpenseFilterDto
                {
                    ProjectId = filter.ProjectId,
                    StartDate = filter.StartDate,
                    EndDate = filter.EndDate,
                    Search = search,
                    Page = 1,
                    PageSize = 200
                }, currentUser);

                var list = items.ToList();
                return new ReportSummaryResponseDto
                {
                    Type = "expenses",
                    Data = list,
                    TotalCount = list.Count
                };
            }

            case "attendance":
            {
                var (items, _) = await _attendanceService.GetAllAsync(new AttendanceFilterDto
                {
                    ProjectId = filter.ProjectId,
                    StartDate = startDate,
                    EndDate = endDate,
                    Page = 1,
                    PageSize = 200
                }, currentUser);

                var list = items.ToList();
                if (!string.IsNullOrWhiteSpace(search))
                {
                    list = list
                        .Where(a =>
                            (a.UserName ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase) ||
                            (a.ProjectName ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase) ||
                            (a.Status ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase))
                        .ToList();
                }

                return new ReportSummaryResponseDto
                {
                    Type = "attendance",
                    Data = list,
                    TotalCount = list.Count
                };
            }

            case "materials":
            {
                var (items, _) = await _materialService.GetAllAsync(new MaterialFilterDto
                {
                    Search = search,
                    Page = 1,
                    PageSize = 200
                }, currentUser);

                var list = items.ToList();
                return new ReportSummaryResponseDto
                {
                    Type = "materials",
                    Data = list,
                    TotalCount = list.Count
                };
            }

            default:
                throw new BadRequestException($"Unsupported report summary type '{filter.Type}'.");
        }
    }
}
