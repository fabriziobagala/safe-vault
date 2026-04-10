using System.Text.RegularExpressions;

namespace SafeVault.Helpers;

/// <summary>
/// Utility class for validating user input such as usernames and email addresses.
/// </summary>
public static partial class ValidationHelpers
{
    /// <summary>
    /// Validates that the username is between 3 and 30 characters and contains only letters, numbers, or underscores.
    /// </summary>
    /// <param name="username">The username to validate.</param>
    /// <returns><see langword="true"/> if the username is valid; otherwise, <see langword="false"/>.</returns>
    public static bool IsValidUsername(string username)
        => UsernameRegex().IsMatch(username);

    /// <summary>
    /// Validates that the email address is in a valid format.
    /// </summary>
    /// <param name="email">The email address to validate.</param>
    /// <returns><see langword="true"/> if the email address is valid; otherwise, <see langword="false"/>.</returns>
    public static bool IsValidEmail(string email)
        => EmailRegex().IsMatch(email);

    // Allows only alphanumeric characters and underscores, 3-30 chars
    [GeneratedRegex(@"^[a-zA-Z0-9_]{3,30}$", RegexOptions.Compiled)]
    private static partial Regex UsernameRegex();

    // RFC 5322-inspired email pattern; deliberately strict
    [GeneratedRegex(@"^[a-zA-Z0-9._%+\-]+@[a-zA-Z0-9.\-]+\.[a-zA-Z]{2,}$", RegexOptions.Compiled)]
    private static partial Regex EmailRegex();
}
