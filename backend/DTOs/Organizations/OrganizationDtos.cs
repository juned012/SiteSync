using System.ComponentModel.DataAnnotations;

namespace SiteSync.API.DTOs.Organizations;

public class UpdateOrganizationDto
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [EmailAddress, MaxLength(200)]
    public string? Email { get; set; }

    [MaxLength(50)]
    public string? Phone { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(100)]
    public string? State { get; set; }

    [MaxLength(50)]
    public string? GstNumber { get; set; }
}

public class OrganizationResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? GstNumber { get; set; }
    public string? LogoUrl { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    // Computed
    public int UserCount { get; set; }
    public int ProjectCount { get; set; }
    public string? AdminName { get; set; }
    public string? PlanName { get; set; }
    public string? SubscriptionStatus { get; set; }
}

public class OrgStatusDto
{
    [Required]
    public string Status { get; set; } = string.Empty;
}

public class OrganizationFilterDto
{
    public string? Status { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
    public int Offset => Math.Max(0, (Page - 1) * PageSize);
}
