namespace SafeVault.Extensions;

/// <summary>
/// Extension methods for <see cref="IConfiguration"/>.
/// </summary>
public static class ConfigurationExtensions
{
    extension(IConfiguration configuration)
    {
        /// <summary>
        /// Retrieves the value for the specified key, throwing if it is absent or empty.
        /// </summary>
        /// <param name="configuration">The configuration instance.</param>
        /// <param name="key">The configuration key.</param>
        /// <returns>The non-null, non-empty configuration value.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="configuration"/> or <paramref name="key"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="key"/> is empty or consists only of white-space characters.</exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown when key value is null, empty, or consists only of white-space characters.
        /// </exception>
        public string GetRequiredValue(string key)
        {
            ArgumentNullException.ThrowIfNull(configuration);
            ArgumentException.ThrowIfNullOrWhiteSpace(key);

            var value = configuration[key];

            if (string.IsNullOrWhiteSpace(value))
                throw new InvalidOperationException($"{key} is not configured.");

            return value;
        }
    }
}
