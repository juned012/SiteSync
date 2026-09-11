using System.ComponentModel.DataAnnotations;

namespace SiteSync.API.DTOs.Projects;

public class CreateProjectDto
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? ProjectCode { get; set; }

    [MaxLength(200)]
    public string? ClientName { get; set; }

    [MaxLength(50)]
    public string? ClientPhone { get; set; }

    [MaxLength(200)]
    public string? ClientEmail { get; set; }

    [MaxLength(100)]
    public string? ProjectType { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    public string? Description { get; set; }

    public DateTime? StartDate { get; set; }
    public DateTime? ExpectedEndDate { get; set; }

    [Range(0, double.MaxValue)]
    public decimal Budget { get; set; }
}

public class UpdateProjectDto
{
    [MaxLength(200)]
    public string? Name { get; set; }

    [MaxLength(200)]
    public string? ClientName { get; set; }

    [MaxLength(50)]
    public string? ClientPhone { get; set; }

    [MaxLength(200)]
    public string? ClientEmail { get; set; }

    [MaxLength(100)]
    public string? ProjectType { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    public string? Description { get; set; }

    public DateTime? StartDate { get; set; }
    public DateTime? ExpectedEndDate { get; set; }
    public DateTime? ActualEndDate { get; set; }

    [Range(0, double.MaxValue)]
    public decimal Budget { get; set; }

    [Range(0, 100)]
    public int Progress { get; set; }

    [Required]
    public string Status { get; set; } = "ACTIVE";
}

public class ProjectResponseDto
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public string? ProjectCode { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ClientName { get; set; }
    public string? ClientPhone { get; set; }
    public string? ClientEmail { get; set; }
    public string? ProjectType { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? Description { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? ExpectedEndDate { get; set; }
    public DateTime? ActualEndDate { get; set; }
    public decimal Budget { get; set; }
    public int Progress { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Computed
    public decimal TotalExpenses { get; set; }
    public int TeamCount { get; set; }
    public int TaskCount { get; set; }
}

public class AssignUserToProjectDto
{
    [Required]
    public int UserId { get; set; }
}

public class ProjectFilterDto
{
    public int? OrgId { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}
