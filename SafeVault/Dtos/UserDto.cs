namespace SafeVault.Dtos;

/// <summary>
/// Data Transfer Object for user information.
/// </summary>
/// <param name="Username">The username of the user.</param>
/// <param name="Email">The email address of the user.</param>
public record UserDto(string Username, string Email);
