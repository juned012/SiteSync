using SiteSync.API.DTOs.Users;
using SiteSync.API.Models;

namespace SiteSync.API.Mappers;

public static class UserMapper
{
    public static UserResponseDto ToResponse(User u, IEnumerable<Project>? assignedProjects = null)
    {
        var dto = new UserResponseDto
        {
            Id = u.Id,
            OrgId = u.OrgId,
            OrgName = u.OrgName,
            Username = u.Username,
            Email = u.Email,
            Phone = u.Phone,
            FullName = u.FullName,
            Role = u.Role,
            EmployeeId = u.EmployeeId,
            Address = u.Address,
            City = u.City,
            State = u.State,
            Skill = u.Skill,
            DailyWage = u.DailyWage,
            JoiningDate = u.JoiningDate,
            ProfileImageUrl = u.ProfileImageUrl,
            EmergencyContact = u.EmergencyContact,
            IsActive = u.IsActive,
            LastLoginAt = u.LastLoginAt,
            CreatedAt = u.CreatedAt
        };

        if (assignedProjects != null)
        {
            var list = assignedProjects.ToList();
            dto.AssignedProjects = list.Select(p => p.Name).ToList();
            dto.AssignedProjectIds = list.Select(p => p.Id).ToList();
        }

        return dto;
    }

    public static User ToEntity(CreateUserDto dto, int? orgId, string passwordHash, string? employeeId)
    {
        return new User
        {
            OrgId = orgId,
            Username = dto.Username,
            Email = dto.Email ?? "",
            Phone = dto.Phone ?? "",
            PasswordHash = passwordHash,
            FullName = dto.FullName,
            Role = dto.Role,
            EmployeeId = employeeId,
            Skill = dto.Skill,
            DailyWage = dto.DailyWage,
            Address = dto.Address,
            City = dto.City,
            State = dto.State,
            EmergencyContact = dto.EmergencyContact,
            JoiningDate = dto.JoiningDate ?? DateTime.UtcNow,
            IsActive = true,
            MustChangePassword = true
        };
    }
}
