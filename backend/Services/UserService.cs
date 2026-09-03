using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.Common.Security;
using SiteSync.API.DTOs.Users;
using SiteSync.API.Mappers;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Services;

public interface IUserService
{
    Task<UserResponseDto> GetByIdAsync(int id, ICurrentUserService currentUser);
    Task<(IEnumerable<UserResponseDto> Items, int Total)> GetUsersAsync(UserFilterDto filter, ICurrentUserService currentUser);
    Task<UserResponseDto> CreateUserAsync(CreateUserDto dto, ICurrentUserService currentUser);
    Task UpdateUserAsync(int id, UpdateUserDto dto, ICurrentUserService currentUser);
    Task ActivateDeactivateAsync(int id, bool isActive, ICurrentUserService currentUser);
    Task DeleteUserAsync(int id, ICurrentUserService currentUser);
}

public class UserService : IUserService
{
    private readonly IUserRepository _users;
    private readonly IProjectRepository _projects;
    private readonly INotificationRepository _notifications;
    private readonly IAuditLogRepository _audit;
    private readonly IPasswordService _password;

    public UserService(
        IUserRepository users,
        IProjectRepository projects,
        INotificationRepository notifications,
        IAuditLogRepository audit,
        IPasswordService password)
    {
        _users = users;
        _projects = projects;
        _notifications = notifications;
        _audit = audit;
        _password = password;
    }

    public async Task<UserResponseDto> GetByIdAsync(int id, ICurrentUserService currentUser)
    {
        var user = await _users.GetByIdAsync(id) ?? throw new NotFoundException("User", id);
        ResourceGuard.EnsureOrgAccess(user.OrgId, currentUser, "user");

        var assigned = (await _projects.GetByUserAssignmentAsync(id)).ToList();
        return UserMapper.ToResponse(user, assigned);
    }

    public async Task<(IEnumerable<UserResponseDto> Items, int Total)> GetUsersAsync(UserFilterDto filter, ICurrentUserService currentUser)
    {
        // Non-SuperAdmin can only see their own org users
        if (!currentUser.IsSuperAdmin)
            filter.OrgId = currentUser.OrgId;

        var items = (await _users.GetAllAsync(filter)).ToList();
        var total = await _users.GetCountAsync(filter);
        var userDtos = items.Select(u => UserMapper.ToResponse(u)).ToList();

        foreach (var u in userDtos)
        {
            var assigned = (await _projects.GetByUserAssignmentAsync(u.Id)).ToList();
            u.AssignedProjects = assigned.Select(p => p.Name).ToList();
            u.AssignedProjectIds = assigned.Select(p => p.Id).ToList();
        }

        return (userDtos, total);
    }

    public async Task<UserResponseDto> CreateUserAsync(CreateUserDto dto, ICurrentUserService currentUser)
    {
        if (!currentUser.IsSuperAdmin && !currentUser.IsAdmin && !currentUser.IsManager)
            throw new ForbiddenException("You do not have permission to create users.");

        // Enforce strong password policy
        PasswordPolicy.Enforce(dto.Password);

        // Validate role creation hierarchy
        RoleHierarchyValidator.ValidateCanAssignRole(dto.Role, currentUser);

        if (await _users.UsernameExistsAsync(dto.Username))
            throw new ConflictException($"Username '{dto.Username}' is already taken.");

        if (!string.IsNullOrEmpty(dto.Email) && await _users.EmailExistsAsync(dto.Email))
            throw new ConflictException($"Email '{dto.Email}' is already registered.");

        var orgId = currentUser.IsSuperAdmin ? (dto.OrgId ?? currentUser.OrgId) : currentUser.OrgId;
        var employeeId = orgId.HasValue ? await _users.GenerateEmployeeIdAsync(orgId.Value) : null;
        var passwordHash = _password.Hash(dto.Password);

        var user = UserMapper.ToEntity(dto, orgId, passwordHash, employeeId);
        var userId = await _users.CreateAsync(user);

        // Project assignment upon creation (supports multiple project IDs or single projectId)
        var projectIdsToAssign = new List<int>();
        if (dto.ProjectId.HasValue && dto.ProjectId.Value > 0)
            projectIdsToAssign.Add(dto.ProjectId.Value);
        if (dto.AssignedProjectIds?.Any() == true)
            projectIdsToAssign.AddRange(dto.AssignedProjectIds.Where(p => p > 0));

        foreach (var projectId in projectIdsToAssign.Distinct())
        {
            await _projects.AssignUserAsync(projectId, userId);
        }

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = orgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Created,
            Entity = "Users",
            EntityId = userId,
            Details = AuditPayloadBuilder.Build(
                summary: $"Created workforce member '{user.FullName}' ({user.Role})",
                payload: new
                {
                    UserId = userId,
                    dto.FullName,
                    dto.Username,
                    dto.Role,
                    dto.Skill,
                    dto.DailyWage,
                    dto.Phone,
                    dto.Email,
                    AssignedProjects = projectIdsToAssign
                }
            )
        });

        // Dispatch Welcome Notification to the newly created user
        await _notifications.CreateAsync(new Notification
        {
            OrgId = orgId,
            UserId = userId,
            Title = "Welcome to SiteSync! 🏗️",
            Message = $"Welcome aboard, {user.FullName}! Your account has been registered with role '{user.Role}'. Log in to check your assigned projects, tasks, attendance, and company updates.",
            Type = AppConstants.NotificationType.Info,
            ReferenceEntity = "User",
            ReferenceId = userId
        });

        var created = await _users.GetByIdAsync(userId);
        var assignedProjects = (await _projects.GetByUserAssignmentAsync(userId)).ToList();
        return UserMapper.ToResponse(created!, assignedProjects);
    }

    public async Task UpdateUserAsync(int id, UpdateUserDto dto, ICurrentUserService currentUser)
    {
        var user = await _users.GetByIdAsync(id) ?? throw new NotFoundException("User", id);
        ResourceGuard.EnsureOrgAccess(user.OrgId, currentUser, "user");
        ResourceGuard.EnsureSelfOrManager(id, currentUser, "update other users' profiles");

        var isManagerOrAbove = currentUser.IsManager || currentUser.IsAdmin || currentUser.IsSuperAdmin;

        var diffs = new Dictionary<string, object>();
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "FullName", user.FullName, dto.FullName);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Email", user.Email, dto.Email);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Phone", user.Phone, dto.Phone);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Skill", user.Skill, dto.Skill);

        if (dto.Address != null) AuditPayloadBuilder.AddDiffIfChanged(diffs, "Address", user.Address, dto.Address);
        if (dto.City != null) AuditPayloadBuilder.AddDiffIfChanged(diffs, "City", user.City, dto.City);

        if (isManagerOrAbove)
        {
            AuditPayloadBuilder.AddDiffIfChanged(diffs, "DailyWage", user.DailyWage, dto.DailyWage);
            AuditPayloadBuilder.AddDiffIfChanged(diffs, "IsActive", user.IsActive, dto.IsActive);
        }

        user.FullName = dto.FullName;
        user.Email = dto.Email ?? "";
        user.Phone = dto.Phone ?? "";
        user.Skill = dto.Skill;
        user.Address = dto.Address ?? user.Address;
        user.City = dto.City ?? user.City;
        user.State = dto.State ?? user.State;
        user.EmergencyContact = dto.EmergencyContact ?? user.EmergencyContact;

        // Only Manager, Admin, or SuperAdmin can alter wage, activation status, and site assignments
        if (isManagerOrAbove)
        {
            user.DailyWage = dto.DailyWage;
            user.IsActive = dto.IsActive;

            if (dto.AssignedProjectIds != null)
            {
                var currentAssigned = (await _projects.GetByUserAssignmentAsync(id)).ToList();
                var currentIds = currentAssigned.Select(p => p.Id).ToHashSet();
                var targetIds = dto.AssignedProjectIds.Where(p => p > 0).ToHashSet();

                if (!currentIds.SetEquals(targetIds))
                {
                    diffs["AssignedProjectIds"] = new { Old = currentIds.ToList(), New = targetIds.ToList() };
                }

                // Unassign removed projects
                foreach (var removeId in currentIds.Where(pid => !targetIds.Contains(pid)))
                {
                    await _projects.UnassignUserAsync(removeId, id);
                }

                // Assign new projects
                foreach (var addId in targetIds.Where(pid => !currentIds.Contains(pid)))
                {
                    await _projects.AssignUserAsync(addId, id);
                }
            }
        }

        await _users.UpdateAsync(user);

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = user.OrgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Updated,
            Entity = "Users",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Updated profile for '{user.FullName}' ({user.Role})",
                payload: dto,
                diffs: diffs
            )
        });
    }

    public async Task ActivateDeactivateAsync(int id, bool isActive, ICurrentUserService currentUser)
    {
        var user = await _users.GetByIdAsync(id) ?? throw new NotFoundException("User", id);
        ResourceGuard.EnsureOrgAccess(user.OrgId, currentUser, "user");

        var oldStatus = user.IsActive;
        await _users.UpdateStatusAsync(id, isActive);

        var diffs = new Dictionary<string, object>
        {
            ["IsActive"] = new { Old = oldStatus, New = isActive }
        };

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = user.OrgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.StatusChanged,
            Entity = "Users",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Changed user status for '{user.FullName}' to {(isActive ? "ACTIVE" : "INACTIVE")}",
                diffs: diffs
            )
        });
    }

    public async Task DeleteUserAsync(int id, ICurrentUserService currentUser)
    {
        var user = await _users.GetByIdAsync(id) ?? throw new NotFoundException("User", id);
        ResourceGuard.EnsureOrgAccess(user.OrgId, currentUser, "user");

        if (user.Role == AppConstants.Roles.SuperAdmin && !currentUser.IsSuperAdmin)
            throw new ForbiddenException("Only Super Admins can delete Super Admin accounts.");

        await _users.DeleteAsync(id);

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = user.OrgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Deleted,
            Entity = "Users",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Deleted user '{user.FullName}' ({user.Role})",
                previousState: user
            )
        });
    }
}
