using System.Net;
using System.Text.RegularExpressions;

namespace SafeVault.Helpers;

/// <summary>
/// Utility class for sanitizing user input to prevent XSS and other injection attacks.
/// </summary>
public static partial class SanitizationHelpers
{
    /// <summary>
    /// Sanitizes a string by removing HTML tags, dangerous URI schemes, and encoding special characters.
    /// </summary>
    /// <param name="input">The input string to sanitize.</param>
    /// <returns>A <see cref="string"/> containing the sanitized text.</returns>
    public static string SanitizeText(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        // Remove HTML tags (eliminates <script>, <img onerror=…>, etc.)
        var result = HtmlTagRegex().Replace(input, string.Empty);

        // Remove dangerous URI schemes (eliminates javascript:, vbscript:, data:)
        result = DangerousSchemeRegex().Replace(result, string.Empty);

        // HTML-encode remaining content (<, >, &, ", ')
        return WebUtility.HtmlEncode(result);
    }

    // Matches any HTML tag, e.g. <script>, <img onerror=…>, etc.
    [GeneratedRegex(@"<[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex HtmlTagRegex();

    // Matches dangerous URI schemes like javascript:, vbscript:, data:
    [GeneratedRegex(@"(?:javascript|vbscript|data)\s*:", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex DangerousSchemeRegex();
}
