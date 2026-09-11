using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.Common.Caching;
using SiteSync.API.Common.Validation;
using SiteSync.API.DTOs.Auth;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Services;

public interface IAuthService
{
    Task<LoginResponseDto> LoginAsync(LoginRequestDto dto);
    Task<LoginResponseDto> RegisterContractorAsync(RegisterContractorDto dto);
    Task ChangePasswordAsync(int userId, ChangePasswordDto dto);
    Task AdminResetPasswordAsync(int adminUserId, int targetUserId, string newPassword, bool forceChange);
    Task LogoutAsync(int userId, int? orgId);
}

public class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly IOrganizationRepository _orgs;
    private readonly ISubscriptionRepository _subs;
    private readonly INotificationRepository _notifications;
    private readonly IAuditLogRepository _audit;
    private readonly IJwtTokenService _jwt;
    private readonly IPasswordService _password;
    private readonly ICacheService _cache;
    private readonly IEmailValidationService _emailValidator;

    public AuthService(IUserRepository users, IOrganizationRepository orgs, ISubscriptionRepository subs,
                       INotificationRepository notifications, IAuditLogRepository audit,
                       IJwtTokenService jwt, IPasswordService password, ICacheService cache,
                       IEmailValidationService emailValidator)
    {
        _users = users; _orgs = orgs; _subs = subs; _notifications = notifications; _audit = audit; _jwt = jwt; _password = password; _cache = cache;
        _emailValidator = emailValidator;
    }

    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto dto)
    {
        var user = await _users.FindByUsernameOrEmailAsync(dto.Username);
        if (user == null)
        {
            await _audit.CreateAsync(new AuditLog
            {
                Action = AppConstants.AuditAction.FailedLogin,
                Entity = "Auth",
                Status = "FAILED",
                Details = AuditPayloadBuilder.Build(
                    summary: $"Failed login attempt for non-existent user identifier '{dto.Username}'",
                    payload: new { AttemptedIdentifier = dto.Username, Reason = "User not found" }
                )
            });
            throw new UnauthorizedException("Invalid username or password");
        }

        if (!_password.Verify(dto.Password, user.PasswordHash))
        {
            await _audit.CreateAsync(new AuditLog
            {
                OrgId = user.OrgId,
                UserId = user.Id,
                Action = AppConstants.AuditAction.FailedLogin,
                Entity = "Auth",
                EntityId = user.Id,
                Status = "FAILED",
                Details = AuditPayloadBuilder.Build(
                    summary: $"Failed login attempt for user '{user.FullName}' ({user.Username}) - Invalid Password",
                    payload: new { user.Id, user.Username, user.Role, Reason = "Invalid password" }
                )
            });
            throw new UnauthorizedException("Invalid username or password");
        }

        if (!user.IsActive)
            throw new UnauthorizedException("Your account has been deactivated. Contact your administrator.");

        // Check if org is suspended (for non-SuperAdmin users)
        if (user.OrgId.HasValue && user.Role != AppConstants.Roles.SuperAdmin)
        {
            var org = await _orgs.GetByIdAsync(user.OrgId.Value);
            if (org?.Status == AppConstants.OrgStatus.Suspended)
                throw new UnauthorizedException("Your organization has been suspended. Contact platform support.");
        }

        await _users.UpdateLastLoginAsync(user.Id);

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = user.OrgId, UserId = user.Id,
            Action = AppConstants.AuditAction.Login, Entity = "Auth", EntityId = user.Id,
            Details = AuditPayloadBuilder.Build(
                summary: $"User '{user.FullName}' ({user.Role}) signed into the system",
                payload: new
                {
                    user.Id,
                    user.Username,
                    user.FullName,
                    user.Role,
                    user.OrgId
                }
            )
        });

        var token = _jwt.GenerateToken(user.Id, user.OrgId, user.Username, user.Role, user.FullName);

        return new LoginResponseDto
        {
            Token = token,
            UserId = user.Id,
            OrgId = user.OrgId,
            Username = user.Username,
            Role = user.Role,
            FullName = user.FullName,
            MustChangePassword = user.MustChangePassword,
            Expires = DateTime.UtcNow.AddHours(12)
        };
    }

    public async Task<LoginResponseDto> RegisterContractorAsync(RegisterContractorDto dto)
    {
        PasswordPolicy.Enforce(dto.Password);

        // Validate and normalize email via centralized pipeline (format, disposable, MX/DNS, and uniqueness)
        var normalizedEmail = await _emailValidator.ValidateAndNormalizeAsync(dto.Email, isRequired: true);

        // Normalize and validate international phone number (defaults to India +91 if dial code omitted)
        var normalizedPhone = PhoneNumberValidator.NormalizeAndValidate(dto.Phone);

        // Validate phone uniqueness
        if (await _users.PhoneExistsAsync(normalizedPhone))
            throw new ConflictException("An account with this phone number already exists.");

        var username = normalizedEmail.Split('@')[0].ToLowerInvariant().Replace(".", "").Replace("+", "");
        if (await _users.UsernameExistsAsync(username))
            username += new Random().Next(100, 999);

        // Create Organization
        var org = new Organization
        {
            Name = dto.CompanyName,
            Email = normalizedEmail,
            Phone = normalizedPhone,
            Address = dto.BusinessAddress,
            City = dto.City,
            State = dto.State,
            GstNumber = dto.GstNumber,
            Status = AppConstants.OrgStatus.Active
        };
        var orgId = await _orgs.CreateAsync(org);

        // Create Company Owner User
        var user = new User
        {
            OrgId = orgId,
            Username = username,
            Email = normalizedEmail,
            Phone = normalizedPhone,
            PasswordHash = _password.Hash(dto.Password),
            FullName = dto.FullName,
            Role = AppConstants.Roles.CompanyOwner,
            EmployeeId = $"OWN-{orgId:D3}-0001",
            City = dto.City,
            State = dto.State,
            JoiningDate = DateTime.UtcNow,
            IsActive = true,
            MustChangePassword = false
        };
        var userId = await _users.CreateAsync(user);

        // Assign FREE_TRIAL subscription — look up plan by name (never hardcode ID)
        var trialPlan = await _subs.GetPlanByNameAsync(AppConstants.PlanNames.FreeTrial);
        var trialPlanId = trialPlan?.Id ?? 1; // Fallback safety
        var trialDays = trialPlan?.TrialDays ?? 14;

        await _subs.CreateSubscriptionAsync(new Subscription
        {
            OrgId = orgId,
            PlanId = trialPlanId,
            Status = AppConstants.SubscriptionStatus.Trial,
            StartDate = DateTime.UtcNow,
            TrialEndsAt = DateTime.UtcNow.AddDays(trialDays)
        });

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = orgId, UserId = userId,
            Action = AppConstants.AuditAction.Created, Entity = "Organizations", EntityId = orgId,
            Details = AuditPayloadBuilder.Build(
                summary: $"New enterprise account '{dto.CompanyName}' registered with company owner '{dto.FullName}'",
                payload: new
                {
                    OrganizationId = orgId,
                    dto.CompanyName,
                    dto.FullName,
                    dto.Email,
                    dto.Phone,
                    dto.City,
                    dto.State,
                    Subscription = "14-Day Free Trial"
                }
            )
        });

        // Dispatch Welcome Notification to the new Company Owner
        await _notifications.CreateAsync(new Notification
        {
            OrgId = orgId,
            UserId = userId,
            Title = "Welcome to SiteSync! 🏗️",
            Message = $"Welcome aboard, {dto.FullName}! Your company account for '{dto.CompanyName}' is now active with a 14-Day Free Trial. Explore your dashboard, create projects, manage workforce, and track operations effortlessly.",
            Type = AppConstants.NotificationType.Info,
            ReferenceEntity = "User",
            ReferenceId = userId
        });

        // Invalidate SuperAdmin dashboard
        _cache.Remove(CacheKeys.Dashboard.SuperAdmin);

        var token = _jwt.GenerateToken(userId, orgId, username, AppConstants.Roles.CompanyOwner, dto.FullName);

        return new LoginResponseDto
        {
            Token = token, UserId = userId, OrgId = orgId,
            Username = username, Role = AppConstants.Roles.CompanyOwner,
            FullName = dto.FullName, MustChangePassword = false,
            Expires = DateTime.UtcNow.AddHours(12)
        };
    }

    public async Task ChangePasswordAsync(int userId, ChangePasswordDto dto)
    {
        PasswordPolicy.Enforce(dto.NewPassword);

        var user = await _users.GetByIdAsync(userId)
            ?? throw new NotFoundException("User", userId);

        if (!_password.Verify(dto.CurrentPassword, user.PasswordHash))
            throw new BadRequestException("Current password is incorrect");

        await _users.UpdatePasswordAsync(userId, _password.Hash(dto.NewPassword), false);

        _cache.Remove(CacheKeys.Users.ById(userId));

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = user.OrgId, UserId = userId,
            Action = AppConstants.AuditAction.PasswordReset, Entity = "Users", EntityId = userId,
            Details = AuditPayloadBuilder.Build(
                summary: $"User '{user.FullName}' changed account password",
                payload: new { user.Id, user.Username, ChangedAt = DateTime.UtcNow }
            )
        });
    }

    public async Task AdminResetPasswordAsync(int adminUserId, int targetUserId, string newPassword, bool forceChange)
    {
        PasswordPolicy.Enforce(newPassword);

        var target = await _users.GetByIdAsync(targetUserId) ?? throw new NotFoundException("User", targetUserId);
        await _users.UpdatePasswordAsync(targetUserId, _password.Hash(newPassword), forceChange);

        _cache.Remove(CacheKeys.Users.ById(targetUserId));

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = target.OrgId,
            UserId = adminUserId,
            Action = AppConstants.AuditAction.PasswordReset, Entity = "Users", EntityId = targetUserId,
            Details = AuditPayloadBuilder.Build(
                summary: $"Administrator reset password for user '{target.FullName}'",
                payload: new { TargetUserId = targetUserId, TargetUsername = target.Username, ForceChange = forceChange }
            )
        });
    }

    public async Task LogoutAsync(int userId, int? orgId)
    {
        var user = await _users.GetByIdAsync(userId);
        var name = user?.FullName ?? $"User #{userId}";
        var role = user?.Role ?? "USER";
        var targetOrgId = orgId ?? user?.OrgId;

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = targetOrgId,
            UserId = userId,
            Action = AppConstants.AuditAction.Logout,
            Entity = "Auth",
            EntityId = userId,
            Status = "SUCCESS",
            Details = AuditPayloadBuilder.Build(
                summary: $"User '{name}' ({role}) signed out of the system",
                payload: new
                {
                    UserId = userId,
                    Username = user?.Username,
                    Role = role,
                    OrgId = targetOrgId,
                    LoggedOutAt = DateTime.UtcNow
                }
            )
        });
    }
}
