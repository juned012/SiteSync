using SiteSync.API.DTOs.Attendance;
using SiteSync.API.Models;

namespace SiteSync.API.Mappers;

public static class AttendanceMapper
{
    public static AttendanceResponseDto ToResponse(AttendanceRecord a) => new()
    {
        Id = a.Id,
        OrgId = a.OrgId,
        UserId = a.UserId,
        UserName = a.UserName,
        ProjectId = a.ProjectId,
        ProjectName = a.ProjectName,
        Date = a.Date,
        Status = a.Status,
        HoursWorked = a.HoursWorked,
        Notes = a.Notes,
        MarkedBy = a.MarkedBy,
        MarkedByName = a.MarkedByName,
        CreatedAt = a.CreatedAt
    };
}
