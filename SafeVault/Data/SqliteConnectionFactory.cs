using Microsoft.Data.Sqlite;

namespace SafeVault.Data;

/// <summary>
/// A factory for creating SQLite connections.
/// </summary>
/// <param name="connectionString">The connection string to be used by the SQLite connections.</param>
public sealed class SqliteConnectionFactory(string connectionString)
{
    private readonly SqliteConnectionStringBuilder _builder = new(connectionString);

    /// <summary>
    /// Gets the connection string used by the factory.
    /// </summary>
    public string ConnectionString => _builder.ConnectionString;

    /// <summary>
    /// Gets the data source (file path) of the SQLite database.
    /// </summary>
    public string DataSource => _builder.DataSource;

    /// <summary>
    /// Creates a new SQLite connection using the configured connection string.
    /// </summary>
    /// <returns>A new <see cref="SqliteConnection"/> instance.</returns>
    public SqliteConnection CreateConnection()
        => new(_builder.ConnectionString);
}
