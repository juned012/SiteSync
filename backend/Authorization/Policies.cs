using SiteSync.API.Common;

namespace SiteSync.API.Authorization;

/// <summary>
/// Named authorization policy constants and configuration.
/// </summary>
public static class Policies
{
    public const string SuperAdminOnly = "SuperAdminOnly";
    public const string CompanyOwnerOrAbove = "CompanyOwnerOrAbove";
    public const string AdminOrAbove = "AdminOrAbove"; // Legacy alias
    public const string ManagerOrAbove = "ManagerOrAbove";
    public const string SupervisorOrAbove = "SupervisorOrAbove";
    public const string AnyAuthenticated = "AnyAuthenticated";

    /// <summary>
    /// Registers all named policies with the authorization builder.
    /// </summary>
    public static void ConfigurePolicies(Microsoft.AspNetCore.Authorization.AuthorizationOptions options)
    {
        options.AddPolicy(SuperAdminOnly, policy =>
            policy.RequireRole(AppConstants.Roles.SuperAdmin));

        options.AddPolicy(CompanyOwnerOrAbove, policy =>
            policy.RequireRole(AppConstants.Roles.SuperAdmin, AppConstants.Roles.CompanyOwner, AppConstants.Roles.Admin));

        options.AddPolicy(AdminOrAbove, policy =>
            policy.RequireRole(AppConstants.Roles.SuperAdmin, AppConstants.Roles.CompanyOwner, AppConstants.Roles.Admin));

        options.AddPolicy(ManagerOrAbove, policy =>
            policy.RequireRole(AppConstants.Roles.SuperAdmin, AppConstants.Roles.CompanyOwner, AppConstants.Roles.Admin, AppConstants.Roles.Manager));

        options.AddPolicy(SupervisorOrAbove, policy =>
            policy.RequireRole(AppConstants.Roles.SuperAdmin, AppConstants.Roles.CompanyOwner, AppConstants.Roles.Admin,
                               AppConstants.Roles.Manager, AppConstants.Roles.Supervisor));

        options.AddPolicy(AnyAuthenticated, policy =>
            policy.RequireAuthenticatedUser());
    }
}
