namespace SafeVault.Services;

/// <summary>
/// Interface for managing a blacklist of revoked JWT tokens.
/// </summary>
public interface ITokenBlacklistService
{
    /// <summary>
    /// Revokes a JWT token by adding its unique identifier (jti) to the blacklist with an expiry time.
    /// </summary>
    /// <param name="jti">The unique identifier of the JWT token.</param>
    /// <param name="expiry">The expiry time of the token.</param>
    void Revoke(string jti, DateTimeOffset expiry);

    /// <summary>
    /// Determines whether a JWT token is revoked by checking if its unique identifier (jti) exists in the blacklist.
    /// </summary>
    /// <param name="jti">The unique identifier of the JWT token.</param>
    /// <returns>True if the token is revoked; otherwise, false.</returns>
    bool IsRevoked(string jti);
}
