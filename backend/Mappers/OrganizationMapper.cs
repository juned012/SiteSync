using SiteSync.API.DTOs.Organizations;
using SiteSync.API.Models;

namespace SiteSync.API.Mappers;

public static class OrganizationMapper
{
    public static OrganizationResponseDto ToResponse(Organization o) => new()
    {
        Id = o.Id,
        Name = o.Name,
        Email = o.Email,
        Phone = o.Phone,
        Address = o.Address,
        City = o.City,
        State = o.State,
        GstNumber = o.GstNumber,
        LogoUrl = o.LogoUrl,
        Status = o.Status,
        CreatedAt = o.CreatedAt,
        UserCount = o.UserCount,
        ProjectCount = o.ProjectCount,
        AdminName = o.AdminName,
        PlanName = o.PlanName,
        SubscriptionStatus = o.SubscriptionStatus
    };
}
