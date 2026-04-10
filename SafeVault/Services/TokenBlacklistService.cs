namespace SafeVault.Services;

/// <summary>
/// In-memory token blacklist service for JWT revocation.
/// </summary>
public sealed class TokenBlacklistService : ITokenBlacklistService
{
    private readonly Dictionary<string, DateTimeOffset> _revokedTokens = [];
    private readonly Lock _lock = new();

    /// <inheritdoc />
    public void Revoke(string jti, DateTimeOffset expiry)
    {
        lock (_lock)
        {
            _revokedTokens[jti] = expiry;
            PurgeExpiredTokens();
        }
    }

    /// <inheritdoc />
    public bool IsRevoked(string jti)
    {
        lock (_lock)
        {
            return _revokedTokens.TryGetValue(jti, out var expiry)
                && expiry > DateTimeOffset.UtcNow;
        }
    }
    
    /// <summary>
    /// Purges expired tokens from the blacklist to prevent unbounded memory growth.
    /// </summary>
    private void PurgeExpiredTokens()
    {
        var now = DateTimeOffset.UtcNow;
        var expired = _revokedTokens
            .Where(kv => kv.Value <= now)
            .Select(kv => kv.Key)
            .ToList();

        foreach (var key in expired)
            _revokedTokens.Remove(key);
    }
}
