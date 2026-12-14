using System.Text.RegularExpressions;

namespace VedhanthFoundation.Services.Reporting;

/// <summary>
/// Removes secrets and identifiers from audit text before it is stored, listed or exported.
/// Audit records are sometimes written from very different code paths, so this runs on the way in
/// and again on the way out.
/// </summary>
public static partial class AuditRedactor
{
    private static readonly string[] SensitiveWords =
    {
        "password", "passcode", "token", "secret", "otp", "cvv", "pin", "pan", "aadhaar",
        "accountnumber", "cardnumber", "sessionid", "bankaccount", "ifsc", "apikey"
    };

    [GeneratedRegex("(?<key>\"[a-z0-9_ .-]+\")\\s*:\\s*\"(?<value>[^\"]*)\"", RegexOptions.IgnoreCase)]
    private static partial Regex JsonPair();

    [GeneratedRegex("(?<key>[a-z0-9_]+)\\s*=\\s*(?<value>[^,&;\\s]+)", RegexOptions.IgnoreCase)]
    private static partial Regex QueryPair();

    [GeneratedRegex("\\b\\d{10,16}\\b")]
    private static partial Regex LongDigits();

    public static string Redact(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;

        var result = JsonPair().Replace(text, m => Sensitive(m.Groups["key"].Value)
            ? $"{m.Groups["key"].Value}: \"[redacted]\""
            : m.Value);

        result = QueryPair().Replace(result, m => Sensitive(m.Groups["key"].Value)
            ? $"{m.Groups["key"].Value}=[redacted]"
            : m.Value);

        // Account and card numbers that were pasted as free text.
        return LongDigits().Replace(result, "[redacted]");
    }

    private static bool Sensitive(string key)
    {
        var normalised = key.Replace("\"", string.Empty).Replace("_", string.Empty).Replace("-", string.Empty)
            .Replace(" ", string.Empty).ToLowerInvariant();
        return SensitiveWords.Any(normalised.Contains);
    }

    /// <summary>First two lines of a change blob, for list rows where the full JSON is too long.</summary>
    public static string Summarise(string? text, int max = 140)
    {
        var redacted = Redact(text).Replace("\r", " ").Replace("\n", " ").Trim();
        return redacted.Length <= max ? redacted : redacted[..max] + "…";
    }
}
