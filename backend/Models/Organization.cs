namespace SiteSync.API.Models;

public class Organization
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
    public string Status { get; set; } = "ACTIVE";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Computed
    public int UserCount { get; set; }
    public int ProjectCount { get; set; }
    public string? AdminName { get; set; }
    public string? PlanName { get; set; }
    public string? SubscriptionStatus { get; set; }
}
