using Microsoft.AspNetCore.Identity;

namespace SafeVault.Entities;

/// <summary>
/// Represents an identity user in the system.
/// </summary>
public class ApplicationUser : IdentityUser
{
    /// <summary>
    /// The date and time when the user was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
