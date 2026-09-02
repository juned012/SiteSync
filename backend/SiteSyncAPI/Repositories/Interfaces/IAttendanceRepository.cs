using SiteSync.API.DTOs.Attendance;
using SiteSync.API.Models;

namespace SiteSync.API.Repositories.Interfaces;

public interface IAttendanceRepository
{
    Task<IEnumerable<AttendanceRecord>> GetByFilterAsync(int orgId, AttendanceFilterDto filter);
    Task<int> GetCountAsync(int orgId, AttendanceFilterDto filter);
    Task<AttendanceRecord?> GetByIdAsync(int id);
    Task<bool> UpsertAsync(AttendanceRecord record);
    Task<int> BulkUpsertAsync(IEnumerable<AttendanceRecord> records);
    Task<AttendanceSummaryDto> GetSummaryAsync(int orgId, int userId, DateTime startDate, DateTime endDate);
    Task<int> GetPresentCountAsync(int orgId, DateTime date, int? projectId = null);
    Task<int> GetAbsentCountAsync(int orgId, DateTime date, int? projectId = null);
}
