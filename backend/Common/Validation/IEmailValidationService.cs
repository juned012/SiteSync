namespace SiteSync.API.Common.Validation;

/// <summary>
/// Centralized email validation and normalization pipeline.
/// Enforces consistent trimming, lowercase normalization, RFC format validation,
/// disposable email blocklist checks, DNS/MX deliverability checks (with fail-open resilience),
/// and application-wide uniqueness across all account and email mutation flows.
/// </summary>
public interface IEmailValidationService
{
    /// <summary>
    /// Validates and normalizes an email address according to the platform pipeline:
    /// 1. Whitespace trimming and lowercase normalization.
    /// 2. RFC format and syntax validation.
    /// 3. Disposable / throwaway domain blocklist check (8,700+ domains).
    /// 4. DNS MX / deliverability record check with cached fail-open resilience.
    /// 5. Database uniqueness check.
    /// </summary>
    /// <param name="email">The raw email input.</param>
    /// <param name="isRequired">Whether an email address is required (e.g. false for Labour users).</param>
    /// <param name="excludeUserId">Optional user ID to exclude during uniqueness check (e.g. for profile/user updates).</param>
    /// <returns>The trimmed, lowercased normalized email string, or empty string if optional and omitted.</returns>
    Task<string> ValidateAndNormalizeAsync(string? email, bool isRequired = true, int? excludeUserId = null);
}
