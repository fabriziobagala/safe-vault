namespace SafeVault.Dtos;

/// <summary>
/// Data Transfer Object for user login credentials.
/// </summary>
/// <param name="Username">The username of the user.</param>
/// <param name="Password">The password of the user.</param>
public record LoginDto(string Username, string Password);
