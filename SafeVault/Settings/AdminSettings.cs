using System.ComponentModel.DataAnnotations;

namespace SafeVault.Settings;

/// <summary>
/// Settings for the initial administrator account.
/// </summary>
public class AdminSettings
{
    /// <summary>
    /// The username of the initial administrator account.
    /// </summary>
    [Required]
    public string Username { get; init; } = string.Empty;

    /// <summary>
    /// The email address of the initial administrator account.
    /// </summary>
    [Required, EmailAddress]
    public string Email { get; init; } = string.Empty;

    /// <summary>
    /// The password for the initial administrator account.
    /// </summary>
    [Required]
    public string Password { get; init; } = string.Empty;
}
