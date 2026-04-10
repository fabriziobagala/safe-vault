using System.ComponentModel.DataAnnotations;

namespace SafeVault.Settings;

/// <summary>
/// Settings for JWT token generation and validation.
/// </summary>
public class JwtSettings
{
    /// <summary>
    /// The secret key used for signing JWT tokens.
    /// </summary>
    [Required]
    public string SecretKey { get; init; } = string.Empty;

    /// <summary>
    /// The issuer of the JWT token.
    /// </summary>
    [Required]
    public string Issuer { get; init; } = string.Empty;

    /// <summary>
    /// The audience for which the JWT token is intended.
    /// </summary>
    [Required]
    public string Audience { get; init; } = string.Empty;

    /// <summary>
    /// The expiration time in minutes for the JWT token.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int ExpiryMinutes { get; init; } = 30;
}
