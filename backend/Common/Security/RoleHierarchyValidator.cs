using SiteSync.API.Auth;
using SiteSync.API.Common;

namespace SiteSync.API.Common.Security;

/// <summary>
/// Centralized validator for role creation and management hierarchy.
/// SuperAdmin -> Can manage all roles
/// CompanyOwner -> Can manage Manager, Supervisor, Labour
/// Manager -> Can manage Supervisor, Labour
/// </summary>
public static class RoleHierarchyValidator
{
    public static void ValidateCanAssignRole(string role, ICurrentUserService currentUser)
    {
        if (currentUser.IsSuperAdmin)
            return;

        var normalizedRole = role?.Trim().ToUpperInvariant() ?? string.Empty;

        if (currentUser.IsCompanyOwner)
        {
            var allowed = new[] { AppConstants.Roles.Manager, AppConstants.Roles.Supervisor, AppConstants.Roles.Labour };
            if (!allowed.Any(a => string.Equals(a, normalizedRole, StringComparison.OrdinalIgnoreCase)))
                throw new ForbiddenException("Company Owners can only create or assign Manager, Supervisor, or Labour roles.");
            return;
        }

        if (currentUser.IsManager)
        {
            var allowed = new[] { AppConstants.Roles.Supervisor, AppConstants.Roles.Labour };
            if (!allowed.Any(a => string.Equals(a, normalizedRole, StringComparison.OrdinalIgnoreCase)))
                throw new ForbiddenException("Managers can only create or assign Supervisor or Labour roles.");
            return;
        }

        throw new ForbiddenException("You do not have permission to manage user roles.");
    }
}
