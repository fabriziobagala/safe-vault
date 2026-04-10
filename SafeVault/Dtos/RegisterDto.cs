namespace SafeVault.Dtos;

/// <summary>
/// Data Transfer Object for user registration.
/// </summary>
/// <param name="Username">The username of the user.</param>
/// <param name="Email">The email address of the user.</param>
/// <param name="Password">The password of the user.</param>
/// <param name="Role">The role of the user. Defaults to "User".</param>
public record RegisterDto(
    string Username,
    string Email,
    string Password,
    string Role = "User");
