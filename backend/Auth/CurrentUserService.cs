using SiteSync.API.Common;
using System.Security.Claims;

namespace SiteSync.API.Auth;

/// <summary>
/// Extracts authenticated user identity from the HTTP context claims.
/// Inject this service into controllers/services to get current user info.
/// </summary>
public interface ICurrentUserService
{
    int UserId { get; }
    int? OrgId { get; }
    string Role { get; }
    string Username { get; }
    string FullName { get; }
    bool IsSuperAdmin { get; }
    bool IsCompanyOwner { get; }
    bool IsAdmin { get; }
    bool IsManager { get; }
    bool IsSupervisor { get; }
    bool IsLabour { get; }
    bool IsAuthenticated { get; }
}

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;

    public int UserId
    {
        get
        {
            var claim = User?.FindFirst(AppConstants.Claims.UserId)?.Value;
            return int.TryParse(claim, out var id) ? id : 0;
        }
    }

    public int? OrgId
    {
        get
        {
            var claim = User?.FindFirst(AppConstants.Claims.OrgId)?.Value;
            return int.TryParse(claim, out var id) ? id : null;
        }
    }

    public string Role => User?.FindFirst(AppConstants.Claims.Role)?.Value
                          ?? User?.FindFirst(ClaimTypes.Role)?.Value
                          ?? string.Empty;

    public string Username => User?.FindFirst(ClaimTypes.Name)?.Value ?? string.Empty;

    public string FullName => User?.FindFirst(AppConstants.Claims.FullName)?.Value ?? string.Empty;

    public bool IsSuperAdmin => Role == AppConstants.Roles.SuperAdmin;
    public bool IsCompanyOwner => Role == AppConstants.Roles.CompanyOwner || Role == AppConstants.Roles.Admin;
    public bool IsAdmin => IsCompanyOwner;
    public bool IsManager => Role == AppConstants.Roles.Manager;
    public bool IsSupervisor => Role == AppConstants.Roles.Supervisor;
    public bool IsLabour => Role == AppConstants.Roles.Labour;
}
