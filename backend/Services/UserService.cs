using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.Common.Caching;
using SiteSync.API.Common.Security;
using SiteSync.API.Common.Validation;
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
    private readonly ISubscriptionEnforcementService _enforcement;
    private readonly ICacheService _cache;
    private readonly IEmailValidationService _emailValidator;

    public UserService(
        IUserRepository users,
        IProjectRepository projects,
        INotificationRepository notifications,
        IAuditLogRepository audit,
        IPasswordService password,
        ISubscriptionEnforcementService enforcement,
        ICacheService cache,
        IEmailValidationService emailValidator)
    {
        _users = users;
        _projects = projects;
        _notifications = notifications;
        _audit = audit;
        _password = password;
        _enforcement = enforcement;
        _cache = cache;
        _emailValidator = emailValidator;
    }

    public async Task<UserResponseDto> GetByIdAsync(int id, ICurrentUserService currentUser)
    {
        var cacheKey = CacheKeys.Users.ById(id);
        var user = await _cache.GetOrCreateAsync(
            cacheKey,
            async () => await _users.GetByIdAsync(id),
            CacheDurations.Users,
            CacheDurations.UsersSliding) ?? throw new NotFoundException("User", id);

        ResourceGuard.EnsureOrgAccess(user.OrgId, currentUser, "user");

        var assigned = (await _projects.GetByUserAssignmentAsync(id)).ToList();
        return UserMapper.ToResponse(user, assigned);
    }

    public async Task<(IEnumerable<UserResponseDto> Items, int Total)> GetUsersAsync(UserFilterDto filter, ICurrentUserService currentUser)
    {
        // Non-SuperAdmin can only see their own org users
        if (!currentUser.IsSuperAdmin)
            filter.OrgId = currentUser.OrgId;

        var orgId = filter.OrgId ?? currentUser.OrgId ?? 0;
        var filterHash = CacheFilterHelper.GetFilterHash(filter);
        var cacheKey = CacheKeys.Users.List(orgId, filterHash);

        var cached = await _cache.GetOrCreateAsync(
            cacheKey,
            async () =>
            {
                var items = (await _users.GetAllAsync(filter)).ToList();
                var total = await _users.GetCountAsync(filter);
                var userDtos = items.Select(u => UserMapper.ToResponse(u)).ToList();

                var userIds = userDtos.Select(u => u.Id).Distinct().ToList();
                var projectLookup = await _projects.GetProjectsByUserIdsAsync(userIds);

                foreach (var u in userDtos)
                {
                    var assigned = projectLookup[u.Id];
                    u.AssignedProjects = assigned.Select(p => p.ProjectName).ToList();
                    u.AssignedProjectIds = assigned.Select(p => p.ProjectId).ToList();
                }

                return (Items: userDtos, Total: total);
            },
            CacheDurations.Users,
            CacheDurations.UsersSliding);

        return (cached.Items, cached.Total);
    }

    public async Task<UserResponseDto> CreateUserAsync(CreateUserDto dto, ICurrentUserService currentUser)
    {
        if (!currentUser.IsSuperAdmin && !currentUser.IsCompanyOwner && !currentUser.IsManager)
            throw new ForbiddenException("You do not have permission to create users.");

        // Enforce strong password policy
        PasswordPolicy.Enforce(dto.Password);

        // Validate role creation hierarchy
        RoleHierarchyValidator.ValidateCanAssignRole(dto.Role, currentUser);

        // Enforce subscription quota for org-scoped users (not SuperAdmin creating global accounts)
        var targetOrgId = currentUser.IsSuperAdmin ? dto.OrgId : currentUser.OrgId;
        if (targetOrgId.HasValue && !currentUser.IsSuperAdmin)
            await _enforcement.EnforceUserQuotaAsync(targetOrgId.Value);

        if (await _users.UsernameExistsAsync(dto.Username))
            throw new ConflictException($"Username '{dto.Username}' is already taken.");

        // Centralized email validation pipeline (trim, lowercase, RFC regex, disposable blocklist, DNS MX, database uniqueness)
        var isLabourRole = string.Equals(dto.Role?.Trim(), AppConstants.Roles.Labour, StringComparison.OrdinalIgnoreCase);
        var normalizedEmail = await _emailValidator.ValidateAndNormalizeAsync(dto.Email, isRequired: !isLabourRole);
        dto.Email = string.IsNullOrWhiteSpace(normalizedEmail) ? null : normalizedEmail;

        // Normalize and validate phone if provided, and check uniqueness
        if (!string.IsNullOrWhiteSpace(dto.Phone))
        {
            var normalizedPhone = PhoneNumberValidator.NormalizeAndValidate(dto.Phone);
            if (await _users.PhoneExistsAsync(normalizedPhone))
                throw new ConflictException($"Phone number '{dto.Phone}' is already registered to another user.");
            dto.Phone = normalizedPhone;
        }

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

        if (orgId.HasValue)
        {
            _cache.RemoveByPrefix(CacheKeys.Users.OrgPrefix(orgId.Value));
            _cache.Remove(CacheKeys.Subscriptions.UsageByOrg(orgId.Value));
            _cache.Remove(CacheKeys.Dashboard.Admin(orgId.Value));
        }

        var created = await _users.GetByIdAsync(userId);
        var assignedProjects = (await _projects.GetByUserAssignmentAsync(userId)).ToList();
        return UserMapper.ToResponse(created!, assignedProjects);
    }

    public async Task UpdateUserAsync(int id, UpdateUserDto dto, ICurrentUserService currentUser)
    {
        var user = await _users.GetByIdAsync(id) ?? throw new NotFoundException("User", id);
        ResourceGuard.EnsureOrgAccess(user.OrgId, currentUser, "user");
        ResourceGuard.EnsureSelfOrManager(id, currentUser, "update other users' profiles");

        var isManagerOrAbove = currentUser.IsManager || currentUser.IsCompanyOwner || currentUser.IsSuperAdmin;

        // Enforce username validation, permissions, and uniqueness if provided
        if (!string.IsNullOrWhiteSpace(dto.Username))
        {
            var normalizedUsername = dto.Username.Trim();
            if (normalizedUsername.Length < 3)
                throw new BadRequestException("Username must be at least 3 characters long.");

            if (normalizedUsername.Length > 50)
                throw new BadRequestException("Username cannot exceed 50 characters.");

            if (!System.Text.RegularExpressions.Regex.IsMatch(normalizedUsername, @"^[a-zA-Z0-9._-]+$"))
                throw new BadRequestException("Username can only contain alphanumeric characters, dots, underscores, and hyphens (no spaces).");

            if (!string.Equals(user.Username, normalizedUsername, StringComparison.OrdinalIgnoreCase))
            {
                if (id != currentUser.UserId)
                    throw new ForbiddenException("You can only change your own username through your personal profile.");

                if (await _users.UsernameExistsAsync(normalizedUsername, excludeUserId: id))
                    throw new ConflictException($"Username '{normalizedUsername}' is already taken. Please choose a different username.");
            }
        }

        // Determine role of target user (either updated role or existing role)
        var targetRole = !string.IsNullOrWhiteSpace(dto.Role) ? dto.Role.Trim().ToUpperInvariant() : user.Role;
        var isLabour = string.Equals(targetRole, AppConstants.Roles.Labour, StringComparison.OrdinalIgnoreCase);

        // Enforce centralized email validation, normalization, and uniqueness check if email was provided
        string normalizedEmail = user.Email ?? "";
        if (dto.Email != null)
        {
            if (string.IsNullOrWhiteSpace(dto.Email))
            {
                if (!isLabour)
                    throw new BadRequestException("Email address is required for non-labour accounts.");
                normalizedEmail = "";
            }
            else
            {
                normalizedEmail = await _emailValidator.ValidateAndNormalizeAsync(dto.Email, isRequired: !isLabour, excludeUserId: id);
            }
        }

        // Normalize and validate phone if provided, and check uniqueness
        string normalizedPhone = user.Phone;
        if (!string.IsNullOrWhiteSpace(dto.Phone))
        {
            normalizedPhone = PhoneNumberValidator.NormalizeAndValidate(dto.Phone);
            if (!string.Equals(user.Phone, normalizedPhone, StringComparison.OrdinalIgnoreCase))
            {
                if (await _users.PhoneExistsAsync(normalizedPhone, excludeUserId: id))
                    throw new ConflictException($"Phone number '{dto.Phone}' is already registered to another user.");
            }
        }
        else
        {
            normalizedPhone = "";
        }

        var diffs = new Dictionary<string, object>();
        if (!string.IsNullOrWhiteSpace(dto.Username))
        {
            AuditPayloadBuilder.AddDiffIfChanged(diffs, "Username", user.Username, dto.Username.Trim());
        }
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "FullName", user.FullName, dto.FullName);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Email", user.Email, normalizedEmail);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Phone", user.Phone, normalizedPhone);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Skill", user.Skill, dto.Skill);

        if (dto.Address != null) AuditPayloadBuilder.AddDiffIfChanged(diffs, "Address", user.Address, dto.Address);
        if (dto.City != null) AuditPayloadBuilder.AddDiffIfChanged(diffs, "City", user.City, dto.City);

        // Role change — only Company Owner/Manager can reassign roles
        if (!string.IsNullOrWhiteSpace(dto.Role))
        {
            var normalizedRole = dto.Role.Trim().ToUpperInvariant();
            if (!string.Equals(normalizedRole, user.Role, StringComparison.OrdinalIgnoreCase))
            {
                if (!isManagerOrAbove)
                    throw new ForbiddenException("Only Managers, Company Owners, or Super Admins can change a user's role.");

                if (user.Id == currentUser.UserId)
                    throw new BadRequestException("You cannot change your own role.");

                if (user.Role == AppConstants.Roles.SuperAdmin && !currentUser.IsSuperAdmin)
                    throw new ForbiddenException("Cannot modify Super Admin role.");

                if ((user.Role == AppConstants.Roles.CompanyOwner || user.Role == AppConstants.Roles.Admin) && !currentUser.IsSuperAdmin)
                    throw new ForbiddenException("Only Super Admins can modify Company Owner roles.");

                // Validate hierarchy for new role
                RoleHierarchyValidator.ValidateCanAssignRole(normalizedRole, currentUser);

                AuditPayloadBuilder.AddDiffIfChanged(diffs, "Role", user.Role, normalizedRole);
                user.Role = normalizedRole;
            }
        }

        if (isManagerOrAbove)
        {
            AuditPayloadBuilder.AddDiffIfChanged(diffs, "DailyWage", user.DailyWage, dto.DailyWage);
            AuditPayloadBuilder.AddDiffIfChanged(diffs, "IsActive", user.IsActive, dto.IsActive);
            user.DailyWage = dto.DailyWage;
            user.IsActive = dto.IsActive;
        }

        if (!string.IsNullOrWhiteSpace(dto.Username)) user.Username = dto.Username.Trim();
        user.FullName = dto.FullName;
        user.Email = normalizedEmail;
        user.Phone = normalizedPhone;
        user.Skill = dto.Skill;
        if (dto.Address != null) user.Address = dto.Address;
        if (dto.City != null) user.City = dto.City;
        user.State = dto.State ?? user.State;
        user.EmergencyContact = dto.EmergencyContact ?? user.EmergencyContact;

        // Sync project assignments if provided
        if (dto.AssignedProjectIds != null)
        {
            if (!currentUser.IsManager && !currentUser.IsCompanyOwner && !currentUser.IsSuperAdmin)
                throw new ForbiddenException("Only Managers, Company Owners, or Super Admins can update project assignments.");

            var currentAssignments = await _projects.GetByUserAssignmentAsync(id);
            var currentIds = currentAssignments.Select(p => p.Id).ToHashSet();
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

        await _users.UpdateAsync(user);

        _cache.Remove(CacheKeys.Users.ById(id));
        if (user.OrgId.HasValue)
        {
            _cache.RemoveByPrefix(CacheKeys.Users.OrgPrefix(user.OrgId.Value));
            _cache.Remove(CacheKeys.Dashboard.Admin(user.OrgId.Value));
            _cache.Remove(CacheKeys.Dashboard.Manager(user.OrgId.Value, id));
            _cache.Remove(CacheKeys.Dashboard.Supervisor(user.OrgId.Value, id));
        }
        _cache.Remove(CacheKeys.Dashboard.Labour(id));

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

        _cache.Remove(CacheKeys.Users.ById(id));
        if (user.OrgId.HasValue)
        {
            _cache.RemoveByPrefix(CacheKeys.Users.OrgPrefix(user.OrgId.Value));
            _cache.Remove(CacheKeys.Subscriptions.UsageByOrg(user.OrgId.Value));
            _cache.Remove(CacheKeys.Dashboard.Admin(user.OrgId.Value));
        }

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

        _cache.Remove(CacheKeys.Users.ById(id));
        if (user.OrgId.HasValue)
        {
            _cache.RemoveByPrefix(CacheKeys.Users.OrgPrefix(user.OrgId.Value));
            _cache.Remove(CacheKeys.Subscriptions.UsageByOrg(user.OrgId.Value));
            _cache.Remove(CacheKeys.Dashboard.Admin(user.OrgId.Value));
            _cache.Remove(CacheKeys.Dashboard.Manager(user.OrgId.Value, id));
            _cache.Remove(CacheKeys.Dashboard.Supervisor(user.OrgId.Value, id));
        }
        _cache.Remove(CacheKeys.Dashboard.Labour(id));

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
