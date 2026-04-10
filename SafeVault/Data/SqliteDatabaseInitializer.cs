namespace SafeVault.Data;

/// <summary>
/// Ensures the SQLite database file and necessary tables exist before the application starts.
/// </summary>
/// <param name="factory">The factory used to create SQLite connections.</param>
public sealed class SqliteDatabaseInitializer(SqliteConnectionFactory factory)
{
    private readonly SqliteConnectionFactory _factory = factory;

    /// <summary>
    /// Ensures the SQLite database file exists. If it doesn't, creates an empty file.
    /// </summary>
    /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
    public async Task EnsureDatabaseAsync()
    {
        var file = _factory.DataSource;

        if (!File.Exists(file))
            await File.Create(file).DisposeAsync();
    }
    
    /// <summary>
    /// Ensures the necessary tables exist in the SQLite database. If they don't, creates them.
    /// </summary>
    /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
    public async Task EnsureTablesAsync()
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS Users (
                UserID INTEGER PRIMARY KEY AUTOINCREMENT,
                Username TEXT,
                Email TEXT
            );";

        await cmd.ExecuteNonQueryAsync();
    }
}
