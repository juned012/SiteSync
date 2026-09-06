using System.Collections.Frozen;
using System.Reflection;

namespace SiteSync.API.Common.Validation;

/// <summary>
/// High-performance disposable/temporary/throwaway email domain blocklist.
/// Loads 8,700+ maintained disposable domains into an immutable FrozenSet for O(1) lookups,
/// with automatic parent-domain/subdomain matching and fail-safe hardcoded fallback.
/// </summary>
public static class DisposableEmailDomains
{
    private static readonly FrozenSet<string> _disposableDomains;

    // Fallback baseline of the most prevalent disposable providers
    private static readonly string[] _fallbackDomains = new[]
    {
        "10minutemail.com", "10minutemail.net", "10minutemail.org", "10minute.mail",
        "tempmail.com", "temp-mail.org", "temp-mail.io", "tempmailaddress.com", "tempail.com",
        "mailinator.com", "guerrillamail.com", "guerrillamail.net", "guerrillamail.biz",
        "guerrillamail.org", "guerrillamailblock.com", "sharklasers.com", "grr.la", "pokemail.net",
        "spam4.me", "throwawaymail.com", "throwawaymail.org", "fakeinbox.com",
        "yopmail.com", "yopmail.fr", "yopmail.net", "trashmail.com", "trashmail.net",
        "trashmail.org", "trashmail.me", "trashmail.ws", "getairmail.com", "dispostable.com",
        "mohmal.com", "mohmal.in", "mohmal.tech", "crazymailing.com", "burnermail.io",
        "nada.ltd", "nada.email", "getnada.com", "inboxkitten.com", "dropmail.me",
        "maildrop.cc", "harakirimail.com", "spamgourmet.com", "armyspy.com", "cuvox.de",
        "dayrep.com", "einrot.com", "fleckens.hu", "gustr.com", "jourrapide.com",
        "rhyta.com", "superrito.com", "teleworm.us", "mailcatch.com", "mytrashmail.com",
        "mailnull.com", "mailnesia.com", "boun.cr", "discard.email", "discardmail.com",
        "discardmail.de", "spatimes.com", "spambog.com", "spambog.de", "spambog.ru",
        "emailondeck.com", "generator.email", "mintemail.com", "deadaddress.com",
        "meltmail.com", "emailfake.com", "fake-box.com", "throwawayemailaddresses.com",
        "zoemail.org", "my10minutemail.com", "jetable.org", "kasmail.com", "klzlk.com",
        "anonbox.net", "tempinbox.com", "byom.de", "displet.com", "spamavert.com",
        "trash-mail.com", "trashmail.at", "trashmail.io", "moakt.com", "moakt.ws",
        "tmailor.com", "tmpmail.net", "tmpmail.org", "luxusmail.com", "bupmail.com"
    };

    static DisposableEmailDomains()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Add fallback domains first
        foreach (var d in _fallbackDomains)
        {
            set.Add(d.Trim().ToLowerInvariant());
        }

        // Try to load full 8,700+ domain list from embedded resource
        try
        {
            var assembly = Assembly.GetExecutingAssembly();
            // Look for resource ending with disposable_email_blocklist.txt
            var resourceName = assembly.GetManifestResourceNames()
                .FirstOrDefault(n => n.EndsWith("disposable_email_blocklist.txt", StringComparison.OrdinalIgnoreCase));

            if (resourceName != null)
            {
                using var stream = assembly.GetManifestResourceStream(resourceName);
                if (stream != null)
                {
                    using var reader = new StreamReader(stream);
                    string? line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        var trimmed = line.Trim();
                        if (!string.IsNullOrEmpty(trimmed) && !trimmed.StartsWith('#'))
                        {
                            set.Add(trimmed.ToLowerInvariant());
                        }
                    }
                }
            }
        }
        catch
        {
            // Silently fall back to already-seeded fallback list
        }

        // Also check if file exists on disk (e.g. for development / container mounts)
        try
        {
            var diskPaths = new[]
            {
                Path.Combine(AppContext.BaseDirectory, "Common", "Validation", "disposable_email_blocklist.txt"),
                Path.Combine(AppContext.BaseDirectory, "disposable_email_blocklist.txt")
            };

            foreach (var path in diskPaths)
            {
                if (File.Exists(path))
                {
                    foreach (var line in File.ReadLines(path))
                    {
                        var trimmed = line.Trim();
                        if (!string.IsNullOrEmpty(trimmed) && !trimmed.StartsWith('#'))
                        {
                            set.Add(trimmed.ToLowerInvariant());
                        }
                    }
                    break;
                }
            }
        }
        catch
        {
            // Fall back safely
        }

        _disposableDomains = set.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Total number of loaded disposable domains.
    /// </summary>
    public static int Count => _disposableDomains.Count;

    /// <summary>
    /// Checks if a domain (or any of its parent domains) is known as a disposable/throwaway provider.
    /// </summary>
    /// <param name="domain">The domain to check (e.g. "mailinator.com" or "sub.tempmail.com").</param>
    /// <returns>True if the domain is disposable; otherwise false.</returns>
    public static bool IsDisposable(string? domain)
    {
        if (string.IsNullOrWhiteSpace(domain))
            return false;

        var current = domain.Trim().ToLowerInvariant().TrimEnd('.');

        // 1. Direct check
        if (_disposableDomains.Contains(current))
            return true;

        // 2. Subdomain check (e.g., "mail.temp.mailinator.com" -> checks "temp.mailinator.com", then "mailinator.com")
        int dotIndex;
        while ((dotIndex = current.IndexOf('.')) >= 0)
        {
            current = current.Substring(dotIndex + 1);
            if (!current.Contains('.'))
                break; // Stop at top-level domain (e.g. "com")

            if (_disposableDomains.Contains(current))
                return true;
        }

        return false;
    }
}
