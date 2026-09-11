using System.ComponentModel.DataAnnotations;

namespace SiteSync.API.DTOs.Users;

public class CreateUserDto
{
    [Required, MaxLength(200)]
    public string FullName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Username { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Email { get; set; }

    [MaxLength(50)]
    public string? Phone { get; set; }

    [Required, MinLength(8), MaxLength(100)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z\d]).{8,}$",
        ErrorMessage = "Password must be at least 8 characters long and contain at least one uppercase letter (A-Z), one lowercase letter (a-z), one number (0-9), and one special character (e.g. !?<>@#$%).")]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Skill { get; set; }

    [Range(0, double.MaxValue)]
    public decimal DailyWage { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(100)]
    public string? State { get; set; }

    [MaxLength(100)]
    public string? EmergencyContact { get; set; }

    public DateTime? JoiningDate { get; set; }

    /// <summary>Optional Organization ID (SuperAdmin only)</summary>
    public int? OrgId { get; set; }

    /// <summary>Optional single Project ID to assign on creation (immutable after create)</summary>
    public int? ProjectId { get; set; }

    /// <summary>Project IDs to assign the new user to on creation (immutable after create)</summary>
    public List<int>? AssignedProjectIds { get; set; }
}

public class UpdateUserDto
{
    [Required, MaxLength(200)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>Optional new username. Users can only update their own username.</summary>
    [MinLength(3, ErrorMessage = "Username must be at least 3 characters long.")]
    [MaxLength(50, ErrorMessage = "Username cannot exceed 50 characters.")]
    [RegularExpression(@"^[a-zA-Z0-9._-]+$", ErrorMessage = "Username can only contain alphanumeric characters, dots, underscores, and hyphens (no spaces).")]
    public string? Username { get; set; }

    /// <summary>Role to assign (Admin/Manager only). Null means no change.</summary>
    public string? Role { get; set; }

    [MaxLength(200)]
    public string? Email { get; set; }

    [MaxLength(50)]
    public string? Phone { get; set; }

    [MaxLength(100)]
    public string? Skill { get; set; }

    [Range(0, double.MaxValue)]
    public decimal DailyWage { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(100)]
    public string? State { get; set; }

    [MaxLength(100)]
    public string? EmergencyContact { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>Updated list of assigned project IDs for the user</summary>
    public List<int>? AssignedProjectIds { get; set; }
}

public class AdminResetPasswordDto
{
    [Required, MinLength(8), MaxLength(100)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z\d]).{8,}$",
        ErrorMessage = "Password must be at least 8 characters long and contain at least one uppercase letter (A-Z), one lowercase letter (a-z), one number (0-9), and one special character (e.g. !?<>@#$%).")]
    public string NewPassword { get; set; } = string.Empty;

    public bool ForceChangeOnLogin { get; set; } = true;
}

public class UserResponseDto
{
    public int Id { get; set; }
    public int? OrgId { get; set; }
    public string? OrgName { get; set; }
    public string Username { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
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
    public bool IsActive { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; }

    // Computed
    public List<string>? AssignedProjects { get; set; }
    public List<int>? AssignedProjectIds { get; set; }
    public int? AttendanceDaysThisMonth { get; set; }
    public decimal? TotalPaymentsThisMonth { get; set; }
}

public class UserFilterDto
{
    public int? OrgId { get; set; }
    public string? Role { get; set; }
    public int? ProjectId { get; set; }
    public bool? IsActive { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
    public int Offset => Math.Max(0, (Page - 1) * PageSize);
}

public class UserProfileUpdateResponseDto
{
    public string? Token { get; set; }
    public UserResponseDto User { get; set; } = null!;
}
