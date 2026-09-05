using System.Text.RegularExpressions;

namespace SiteSync.API.Common;

/// <summary>
/// International phone number validator and normalizer.
/// Enforces country-specific dialing codes, national length rules, mobile prefix patterns,
/// and standardizes storage in E.164 format (+<countryCode><nationalDigits>).
/// </summary>
public static class PhoneNumberValidator
{
    public class CountryRule
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string DialCode { get; set; } = string.Empty; // e.g. "+91"
        public int MinLength { get; set; }
        public int MaxLength { get; set; }
        public string? Pattern { get; set; }
        public string Sample { get; set; } = string.Empty;
        public bool StripLeadingZero { get; set; } = true;
    }

    public static readonly IReadOnlyList<CountryRule> SupportedCountries = new List<CountryRule>
    {
        new CountryRule { Code = "IN", Name = "India", DialCode = "+91", MinLength = 10, MaxLength = 10, Pattern = @"^[6-9]\d{9}$", Sample = "+91 98765 43210", StripLeadingZero = true },
        new CountryRule { Code = "US", Name = "United States / Canada", DialCode = "+1", MinLength = 10, MaxLength = 10, Pattern = @"^[2-9]\d{9}$", Sample = "+1 (555) 234-5678", StripLeadingZero = false },
        new CountryRule { Code = "GB", Name = "United Kingdom", DialCode = "+44", MinLength = 10, MaxLength = 10, Pattern = @"^[1-9]\d{9}$", Sample = "+44 7911 123456", StripLeadingZero = true },
        new CountryRule { Code = "AE", Name = "United Arab Emirates", DialCode = "+971", MinLength = 9, MaxLength = 9, Pattern = @"^5\d{8}$", Sample = "+971 50 123 4567", StripLeadingZero = true },
        new CountryRule { Code = "SA", Name = "Saudi Arabia", DialCode = "+966", MinLength = 9, MaxLength = 9, Pattern = @"^5\d{8}$", Sample = "+966 50 123 4567", StripLeadingZero = true },
        new CountryRule { Code = "AU", Name = "Australia", DialCode = "+61", MinLength = 9, MaxLength = 9, Pattern = @"^4\d{8}$", Sample = "+61 412 345 678", StripLeadingZero = true },
        new CountryRule { Code = "SG", Name = "Singapore", DialCode = "+65", MinLength = 8, MaxLength = 8, Pattern = @"^[89]\d{7}$", Sample = "+65 8123 4567", StripLeadingZero = false },
        new CountryRule { Code = "QA", Name = "Qatar", DialCode = "+974", MinLength = 8, MaxLength = 8, Pattern = @"^[3567]\d{7}$", Sample = "+974 3312 3456", StripLeadingZero = false },
        new CountryRule { Code = "OM", Name = "Oman", DialCode = "+968", MinLength = 8, MaxLength = 8, Pattern = @"^[79]\d{7}$", Sample = "+968 9123 4567", StripLeadingZero = false },
        new CountryRule { Code = "KW", Name = "Kuwait", DialCode = "+965", MinLength = 8, MaxLength = 8, Pattern = @"^[569]\d{7}$", Sample = "+965 5123 4567", StripLeadingZero = false },
        new CountryRule { Code = "BH", Name = "Bahrain", DialCode = "+973", MinLength = 8, MaxLength = 8, Pattern = @"^3\d{7}$", Sample = "+973 3612 3456", StripLeadingZero = false },
        new CountryRule { Code = "DE", Name = "Germany", DialCode = "+49", MinLength = 10, MaxLength = 11, Pattern = @"^1[5-7]\d{8,9}$", Sample = "+49 151 23456789", StripLeadingZero = true },
        new CountryRule { Code = "FR", Name = "France", DialCode = "+33", MinLength = 9, MaxLength = 9, Pattern = @"^[67]\d{8}$", Sample = "+33 6 12 34 56 78", StripLeadingZero = true },
        new CountryRule { Code = "MY", Name = "Malaysia", DialCode = "+60", MinLength = 9, MaxLength = 10, Pattern = @"^1\d{8,9}$", Sample = "+60 12-345 6789", StripLeadingZero = true },
        new CountryRule { Code = "PH", Name = "Philippines", DialCode = "+63", MinLength = 10, MaxLength = 10, Pattern = @"^9\d{9}$", Sample = "+63 917 123 4567", StripLeadingZero = true },
        new CountryRule { Code = "ZA", Name = "South Africa", DialCode = "+27", MinLength = 9, MaxLength = 9, Pattern = @"^[6-8]\d{8}$", Sample = "+27 71 123 4567", StripLeadingZero = true },
        new CountryRule { Code = "NZ", Name = "New Zealand", DialCode = "+64", MinLength = 8, MaxLength = 10, Pattern = @"^2\d{7,9}$", Sample = "+64 21 123 4567", StripLeadingZero = true },
        new CountryRule { Code = "JP", Name = "Japan", DialCode = "+81", MinLength = 10, MaxLength = 10, Pattern = @"^[7-9]0\d{8}$", Sample = "+81 90 1234 5678", StripLeadingZero = true },
        new CountryRule { Code = "ES", Name = "Spain", DialCode = "+34", MinLength = 9, MaxLength = 9, Pattern = @"^[67]\d{8}$", Sample = "+34 612 34 56 78", StripLeadingZero = false },
        new CountryRule { Code = "IT", Name = "Italy", DialCode = "+39", MinLength = 9, MaxLength = 10, Pattern = @"^3\d{8,9}$", Sample = "+39 312 345 6789", StripLeadingZero = false },
        new CountryRule { Code = "BR", Name = "Brazil", DialCode = "+55", MinLength = 10, MaxLength = 11, Pattern = @"^[1-9]{2}9?\d{8}$", Sample = "+55 11 91234-5678", StripLeadingZero = false },
        new CountryRule { Code = "MX", Name = "Mexico", DialCode = "+52", MinLength = 10, MaxLength = 10, Pattern = @"^[1-9]\d{9}$", Sample = "+52 55 1234 5678", StripLeadingZero = false },
        new CountryRule { Code = "NL", Name = "Netherlands", DialCode = "+31", MinLength = 9, MaxLength = 9, Pattern = @"^6\d{8}$", Sample = "+31 6 12345678", StripLeadingZero = true },
        new CountryRule { Code = "SE", Name = "Sweden", DialCode = "+46", MinLength = 9, MaxLength = 9, Pattern = @"^7\d{8}$", Sample = "+46 70 123 45 67", StripLeadingZero = true },
        new CountryRule { Code = "CH", Name = "Switzerland", DialCode = "+41", MinLength = 9, MaxLength = 9, Pattern = @"^7\d{8}$", Sample = "+41 78 123 45 67", StripLeadingZero = true },
        new CountryRule { Code = "IE", Name = "Ireland", DialCode = "+353", MinLength = 9, MaxLength = 9, Pattern = @"^8\d{8}$", Sample = "+353 83 123 4567", StripLeadingZero = true },
        new CountryRule { Code = "TR", Name = "Turkey", DialCode = "+90", MinLength = 10, MaxLength = 10, Pattern = @"^5\d{9}$", Sample = "+90 532 123 45 67", StripLeadingZero = true },
        new CountryRule { Code = "CN", Name = "China", DialCode = "+86", MinLength = 11, MaxLength = 11, Pattern = @"^1[3-9]\d{9}$", Sample = "+86 138 0013 8000", StripLeadingZero = false },
        new CountryRule { Code = "ID", Name = "Indonesia", DialCode = "+62", MinLength = 9, MaxLength = 12, Pattern = @"^8\d{8,11}$", Sample = "+62 812-3456-7890", StripLeadingZero = true },
        new CountryRule { Code = "BD", Name = "Bangladesh", DialCode = "+880", MinLength = 10, MaxLength = 10, Pattern = @"^1[3-9]\d{8}$", Sample = "+880 1712-345678", StripLeadingZero = true },
        new CountryRule { Code = "NP", Name = "Nepal", DialCode = "+977", MinLength = 10, MaxLength = 10, Pattern = @"^9[78]\d{8}$", Sample = "+977 984-1234567", StripLeadingZero = false },
        new CountryRule { Code = "LK", Name = "Sri Lanka", DialCode = "+94", MinLength = 9, MaxLength = 9, Pattern = @"^7[0-8]\d{7}$", Sample = "+94 71 234 5678", StripLeadingZero = true }
    };

    // Pre-sorted by DialCode length descending for prefix matching
    private static readonly List<CountryRule> SortedRules = SupportedCountries
        .OrderByDescending(r => r.DialCode.Length)
        .ToList();

    /// <summary>
    /// Validates and standardizes a phone number into E.164 format.
    /// Throws BadRequestException if invalid.
    /// </summary>
    public static string NormalizeAndValidate(string? phone, string defaultCountryCode = "IN")
    {
        if (string.IsNullOrWhiteSpace(phone))
            throw new BadRequestException("Phone number is required.");

        var raw = phone.Trim();

        // 1. Guard against invalid characters
        // Allowed characters during entry: digits, '+', ' ', '-', '(', ')', '.'
        if (Regex.IsMatch(raw, @"[^\d\+\s\-\(\)\.]"))
            throw new BadRequestException("Phone number contains invalid characters. Only digits and country code are allowed.");

        // Clean out formatting characters: spaces, hyphens, parentheses, dots
        var cleaned = Regex.Replace(raw, @"[\s\-\(\)\.]", "");

        if (string.IsNullOrEmpty(cleaned))
            throw new BadRequestException("Phone number cannot be empty.");

        // Check for multiple '+' signs or '+' not at the start
        if (cleaned.Count(c => c == '+') > 1 || (cleaned.Contains('+') && !cleaned.StartsWith("+")))
            throw new BadRequestException("Malformed phone number. Country code '+' must only appear once at the start.");

        var defaultRule = SupportedCountries.FirstOrDefault(r => r.Code.Equals(defaultCountryCode, StringComparison.OrdinalIgnoreCase))
                          ?? SupportedCountries[0];

        CountryRule? matchedRule = null;
        string nationalDigits = string.Empty;
        string dialCode = string.Empty;

        if (cleaned.StartsWith("+"))
        {
            // Match against known country rules
            foreach (var rule in SortedRules)
            {
                if (cleaned.StartsWith(rule.DialCode))
                {
                    matchedRule = rule;
                    dialCode = rule.DialCode;
                    nationalDigits = cleaned.Substring(rule.DialCode.Length);
                    break;
                }
            }

            if (matchedRule == null)
            {
                // Unrecognized dial code
                // Verify if it's a valid general ITU-T E.164 (+ followed by 7 to 15 digits)
                var generalDigits = cleaned.Substring(1);
                if (!Regex.IsMatch(generalDigits, @"^\d{7,15}$"))
                    throw new BadRequestException("Invalid or unsupported country dialing code.");

                return cleaned; // Allow standard valid international numbers outside explicit presets
            }

            // Check if user accidentally duplicated dial code, e.g. "+91919876543210"
            var dialDigits = dialCode.TrimStart('+');
            if (nationalDigits.StartsWith(dialDigits) && nationalDigits.Length > matchedRule.MaxLength)
            {
                nationalDigits = nationalDigits.Substring(dialDigits.Length);
            }
        }
        else
        {
            var defaultDialDigits = defaultRule.DialCode.TrimStart('+');

            // Did the user enter the default country dial code as a prefix?
            // E.g. for India (dialDigits = "91", MaxLength = 10):
            // If cleaned starts with "91" AND cleaned.Length > defaultRule.MaxLength (e.g. 12 digits: "919876543210")
            // then strip the dial code. BUT if cleaned.Length <= defaultRule.MaxLength (e.g. 10 digits "9123456789"),
            // do NOT strip it because it's a valid 10-digit national number!
            if (cleaned.StartsWith(defaultDialDigits) && cleaned.Length > defaultRule.MaxLength)
            {
                matchedRule = defaultRule;
                dialCode = defaultRule.DialCode;
                nationalDigits = cleaned.Substring(defaultDialDigits.Length);
            }
            else
            {
                // Check if user entered another known country's dial code without '+'
                foreach (var rule in SortedRules)
                {
                    if (rule.Code.Equals(defaultRule.Code, StringComparison.OrdinalIgnoreCase))
                        continue;

                    var ruleDialDigits = rule.DialCode.TrimStart('+');
                    if (cleaned.StartsWith(ruleDialDigits) && cleaned.Length == ruleDialDigits.Length + rule.MaxLength)
                    {
                        matchedRule = rule;
                        dialCode = rule.DialCode;
                        nationalDigits = cleaned.Substring(ruleDialDigits.Length);
                        break;
                    }
                }

                // If not matched to another country, treat as national digits for defaultRule
                if (matchedRule == null)
                {
                    matchedRule = defaultRule;
                    dialCode = defaultRule.DialCode;
                    nationalDigits = cleaned;
                }
            }
        }

        // 2. Strip leading trunk zero if applicable (e.g. India '09876543210' -> '9876543210')
        if (matchedRule.StripLeadingZero && nationalDigits.StartsWith("0") && nationalDigits.Length > matchedRule.MinLength)
        {
            nationalDigits = nationalDigits.TrimStart('0');
        }

        // Strip duplicate dial digits if still present after trunk zero removal
        var ruleDialDigitsClean = matchedRule.DialCode.TrimStart('+');
        if (nationalDigits.StartsWith(ruleDialDigitsClean) && nationalDigits.Length > matchedRule.MaxLength)
        {
            nationalDigits = nationalDigits.Substring(ruleDialDigitsClean.Length);
        }

        // 3. Ensure nationalDigits only contains numbers
        if (!Regex.IsMatch(nationalDigits, @"^\d+$"))
            throw new BadRequestException($"Phone number for {matchedRule.Name} contains invalid digits.");

        // 4. Validate exact rules for India
        if (matchedRule.Code == "IN")
        {
            if (nationalDigits.Length != 10)
            {
                throw new BadRequestException($"India mobile number must be exactly 10 digits (received {nationalDigits.Length} digits). Example: +91 98765 43210");
            }

            if (!Regex.IsMatch(nationalDigits, @"^[6-9]\d{9}$"))
            {
                throw new BadRequestException("India mobile numbers must start with 6, 7, 8, or 9.");
            }
        }
        else
        {
            // Country-specific length validation
            if (matchedRule.MinLength == matchedRule.MaxLength)
            {
                if (nationalDigits.Length != matchedRule.MinLength)
                {
                    throw new BadRequestException($"{matchedRule.Name} phone number must be exactly {matchedRule.MinLength} digits (received {nationalDigits.Length} digits). Example: {matchedRule.Sample}");
                }
            }
            else
            {
                if (nationalDigits.Length < matchedRule.MinLength || nationalDigits.Length > matchedRule.MaxLength)
                {
                    throw new BadRequestException($"{matchedRule.Name} phone number must be between {matchedRule.MinLength} and {matchedRule.MaxLength} digits. Example: {matchedRule.Sample}");
                }
            }

            // Country-specific pattern check if present
            if (!string.IsNullOrEmpty(matchedRule.Pattern) && !Regex.IsMatch(nationalDigits, matchedRule.Pattern))
            {
                throw new BadRequestException($"Invalid phone number format for {matchedRule.Name}. Expected format like {matchedRule.Sample}");
            }
        }

        // 5. Resulting standardized international E.164 format: +<countryCode><nationalDigits>
        return $"{dialCode}{nationalDigits}";
    }

    /// <summary>
    /// Try validate and normalize without throwing.
    /// </summary>
    public static bool TryNormalizeAndValidate(string? phone, out string normalized, out string? errorMessage, string defaultCountryCode = "IN")
    {
        try
        {
            normalized = NormalizeAndValidate(phone, defaultCountryCode);
            errorMessage = null;
            return true;
        }
        catch (BadRequestException ex)
        {
            normalized = string.Empty;
            errorMessage = ex.Message;
            return false;
        }
        catch (Exception)
        {
            normalized = string.Empty;
            errorMessage = "Invalid phone number format.";
            return false;
        }
    }
}
