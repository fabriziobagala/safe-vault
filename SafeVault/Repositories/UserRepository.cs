using SafeVault.Data;
using SafeVault.Entities;

namespace SafeVault.Repositories;

/// <summary>
/// Repository for managing user data in the SQLite database.
/// </summary>
/// <param name="factory">The factory used to create SQLite connections.</param>
public class UserRepository(SqliteConnectionFactory factory)
    : IUserRepository
{
    private readonly SqliteConnectionFactory _factory = factory;

    /// <inheritdoc />
    public async Task<bool> AddUserAsync(
        string username,
        string email)
    {
        using var connection = _factory.CreateConnection();
        await connection.OpenAsync();

        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO Users (Username, Email) VALUES (@username, @email)";
        command.Parameters.AddWithValue("@username", username);
        command.Parameters.AddWithValue("@email", email);

        var result = await command.ExecuteNonQueryAsync();
        return result > 0;
    }

    /// <inheritdoc />
    public async Task<User?> GetUserByUsernameAsync(string username)
    {
        using var connection = _factory.CreateConnection();
        await connection.OpenAsync();

        using var command = connection.CreateCommand();
        command.CommandText = "SELECT UserID, Username, Email FROM Users WHERE Username = @username";
        command.Parameters.AddWithValue("@username", username);

        using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new User(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2)
            );
        }

        return null;
    }
}
