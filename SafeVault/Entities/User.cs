namespace SafeVault.Entities;

/// <summary>
/// Represents a user in the system.
/// </summary>
/// <param name="UserID">The unique identifier for the user.</param>
/// <param name="Username">The username of the user.</param>
/// <param name="Email">The email address of the user.</param>
public record User(int UserID, string Username, string Email);
