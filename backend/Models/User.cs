namespace SiteSync.API.Models;

public class User
{
    public int Id { get; set; }
    public int? OrgId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string? EmployeeId { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Skill { get; set; }
    public decimal DailyWage { get; set; }
    public DateTime? JoiningDate { get; set; }
    public string? ProfileImageUrl { get; set; }
    public string? EmergencyContact { get; set; }
    public bool IsActive { get; set; } = true;
    public bool MustChangePassword { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation / computed
    public string? OrgName { get; set; }
}
