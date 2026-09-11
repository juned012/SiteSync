using SiteSync.API.Auth;
using SiteSync.API.Common;

namespace SiteSync.API.Common.Security;

/// <summary>
/// Centralized guard for enforcing tenant and organization isolation boundaries.
/// Prevents cross-tenant data access and unauthorized resource mutation.
/// </summary>
public static class ResourceGuard
{
    /// <summary>
    /// Enforces that the current user has access to the specified organization.
    /// SuperAdmin has universal access; all other roles can only access their own organization.
    /// </summary>
    public static void EnsureOrgAccess(int? resourceOrgId, ICurrentUserService currentUser, string resourceName = "Resource")
    {
        if (currentUser.IsSuperAdmin)
            return;

        if (!currentUser.OrgId.HasValue)
            throw new ForbiddenException("Organization context is missing for current user.");

        if (resourceOrgId.HasValue && resourceOrgId.Value != currentUser.OrgId.Value)
            throw new ForbiddenException($"Access denied. You cannot access {resourceName.ToLowerInvariant()} belonging to another organization.");
    }

    /// <summary>
    /// Enforces that an operation is performed either on the user's own account or by a Manager/Company Owner.
    /// </summary>
    public static void EnsureSelfOrManager(int targetUserId, ICurrentUserService currentUser, string actionDescription = "perform this action")
    {
        var isSelf = currentUser.UserId == targetUserId;
        var isManagerOrAbove = currentUser.IsManager || currentUser.IsCompanyOwner || currentUser.IsSuperAdmin;

        if (!isSelf && !isManagerOrAbove)
        {
            throw new ForbiddenException($"You do not have permission to {actionDescription}.");
        }
    }

    /// <summary>
    /// Ensures that an organization context is present for the current user.
    /// </summary>
    public static int RequireOrgId(ICurrentUserService currentUser)
    {
        if (currentUser.IsSuperAdmin && !currentUser.OrgId.HasValue)
        {
            throw new ForbiddenException("Super Admin cannot access tenant-specific operations. Please use platform management endpoints.");
        }

        if (!currentUser.OrgId.HasValue)
            throw new BadRequestException("No organization context found for this request.");

        return currentUser.OrgId.Value;
    }
}
