using SafeVault.Entities;

namespace SafeVault.Repositories;

/// <summary>
/// Interface for user repository to manage user data in the database.
/// </summary>
public interface IUserRepository
{
    /// <summary>
    /// Adds a new user to the database with the specified username and email.
    /// </summary>
    /// <param name="username">The username of the new user.</param>
    /// <param name="email">The email address of the new user.</param>
    /// <returns><see langword="true"/> if the user was added successfully; otherwise, <see langword="false"/>.</returns>
    Task<bool> AddUserAsync(string username, string email);
    
    /// <summary>
    /// Retrieves a user from the database by their username.
    /// </summary>
    /// <param name="username">The username of the user to retrieve.</param>
    /// <returns>The <see cref="User"/> if found; otherwise, <see langword="null"/>.</returns>
    Task<User?> GetUserByUsernameAsync(string username);
}
