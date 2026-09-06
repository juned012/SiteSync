using DnsClient;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using SiteSync.API.Repositories.Interfaces;
using System.Text.RegularExpressions;

namespace SiteSync.API.Common.Validation;

/// <summary>
/// Production-grade implementation of centralized email validation.
/// Pipeline:
/// 1. Trimming and lowercase normalization.
/// 2. Strict RFC 5322 regex and length format validation.
/// 3. Disposable/temporary domain blocklist inspection (8,700+ domains with subdomain hierarchy).
/// 4. DNS MX record validation with RFC 5321 A/AAAA fallback, in-memory caching, and fail-open resilience.
/// 5. Global database uniqueness check against the Users table.
/// </summary>
public class EmailValidationService : IEmailValidationService
{
    private readonly IUserRepository _userRepository;
    private readonly ILookupClient _dnsClient;
    private readonly IMemoryCache _cache;
    private readonly ILogger<EmailValidationService> _logger;

    // RFC 5322 compliant regex for practical email validation
    private static readonly Regex EmailRegex = new(
        @"^[a-zA-Z0-9.!#$%&'*+/=?^_`{|}~-]+@[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?(?:\.[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?)+$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(250));

    public EmailValidationService(
        IUserRepository userRepository,
        ILookupClient dnsClient,
        IMemoryCache cache,
        ILogger<EmailValidationService> logger)
    {
        _userRepository = userRepository;
        _dnsClient = dnsClient;
        _cache = cache;
        _logger = logger;
    }

    public async Task<string> ValidateAndNormalizeAsync(string? email, bool isRequired = true, int? excludeUserId = null)
    {
        // 1. Check empty/whitespace
        if (string.IsNullOrWhiteSpace(email))
        {
            if (isRequired)
                throw new BadRequestException("Email address is required.");

            return string.Empty;
        }

        // 2. Normalize: trim whitespace and convert to lowercase invariant
        var normalized = email.Trim().ToLowerInvariant();

        // 3. Format and length validation
        if (normalized.Length > 200)
            throw new BadRequestException("Email address cannot exceed 200 characters.");

        var atIndex = normalized.IndexOf('@');
        if (atIndex <= 0 || atIndex != normalized.LastIndexOf('@'))
            throw new BadRequestException("Please enter a valid email address with a single '@' symbol.");

        var localPart = normalized.Substring(0, atIndex);
        var domain = normalized.Substring(atIndex + 1);

        if (localPart.Length > 64)
            throw new BadRequestException("Email username portion cannot exceed 64 characters.");

        if (domain.Length < 3 || domain.Length > 253)
            throw new BadRequestException("Email domain portion is invalid.");

        if (!EmailRegex.IsMatch(normalized))
            throw new BadRequestException("The email address format is invalid. Please enter a valid email address.");

        if (!domain.Contains('.'))
            throw new BadRequestException("The email domain must contain a valid top-level domain.");

        var domainLabels = domain.Split('.');
        var tld = domainLabels.Last();
        if (tld.Length < 2 || !tld.All(char.IsLetter))
            throw new BadRequestException("The email domain extension is invalid.");

        foreach (var label in domainLabels)
        {
            if (string.IsNullOrEmpty(label) || label.StartsWith('-') || label.EndsWith('-'))
                throw new BadRequestException("The email domain format is invalid.");
        }

        // 4. Check against disposable / temporary email domains blocklist
        if (DisposableEmailDomains.IsDisposable(domain))
        {
            throw new BadRequestException("Temporary, disposable, or throwaway email addresses are not permitted. Please use a valid personal or business email address.");
        }

        // 5. Check DNS MX / deliverability records (cached, with fail-open resilience)
        await ValidateDomainDnsAsync(domain);

        // 6. Application-level database uniqueness check
        if (await _userRepository.EmailExistsAsync(normalized, excludeUserId))
        {
            throw new ConflictException("An account with this email address already exists.");
        }

        return normalized;
    }

    private async Task ValidateDomainDnsAsync(string domain)
    {
        var cacheKey = $"email_domain_dns_valid:{domain}";

        if (_cache.TryGetValue(cacheKey, out bool isDeliverable))
        {
            if (!isDeliverable)
            {
                throw new BadRequestException($"The email domain '{domain}' does not have valid mail exchange (MX) records and cannot receive email.");
            }
            return;
        }

        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));

            // Query MX records
            var mxResult = await _dnsClient.QueryAsync(domain, QueryType.MX, cancellationToken: cts.Token);
            var mxRecords = mxResult?.Answers?.MxRecords()?.ToList() ?? new List<DnsClient.Protocol.MxRecord>();

            // RFC 7505 Null MX record check: priority 0 and exchange "." designates domain does NOT accept mail
            var hasValidMx = mxRecords.Any(mx =>
                !string.IsNullOrWhiteSpace(mx.Exchange.Value) &&
                mx.Exchange.Value.TrimEnd('.') != "");

            if (hasValidMx)
            {
                // Cache valid domain for 1 hour
                _cache.Set(cacheKey, true, TimeSpan.FromHours(1));
                return;
            }

            // RFC 5321 fallback: check A or AAAA records
            var aResult = await _dnsClient.QueryAsync(domain, QueryType.A, cancellationToken: cts.Token);
            var aaaaResult = await _dnsClient.QueryAsync(domain, QueryType.AAAA, cancellationToken: cts.Token);

            var hasAddressRecord = (aResult?.Answers?.ARecords()?.Any() == true) ||
                                  (aaaaResult?.Answers?.AaaaRecords()?.Any() == true);

            if (hasAddressRecord)
            {
                _cache.Set(cacheKey, true, TimeSpan.FromHours(1));
                return;
            }

            // Neither MX nor A/AAAA records exist: domain cannot receive email
            _cache.Set(cacheKey, false, TimeSpan.FromMinutes(15));
            throw new BadRequestException($"The email domain '{domain}' does not exist or has no valid mail exchange (MX) records to receive email.");
        }
        catch (BadRequestException)
        {
            throw;
        }
        catch (Exception ex)
        {
            // Fail-open for temporary network glitches, DNS timeouts, socket errors, or offline dev environments
            _logger.LogWarning(ex, "DNS MX lookup for domain '{Domain}' encountered a network/timeout exception. Failing open to prevent blocking valid users.", domain);
        }
    }
}
