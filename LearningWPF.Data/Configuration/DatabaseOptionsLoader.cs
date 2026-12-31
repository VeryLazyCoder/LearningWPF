using System.Text.Json;

namespace LearningWPF.Data.Configuration;

public static class DatabaseOptionsLoader
{
    public const string ProviderEnvVar = "BRODILKA_DB_PROVIDER";
    public const string ConnectionStringEnvVar = "BRODILKA_CONNECTION_STRING";

    public static DatabaseOptions Load(
        string? configFilePath = null,
        Func<string, string?>? getEnvironmentVariable = null)
    {
        var options = new DatabaseOptions();
        var path = configFilePath ?? Path.Combine(AppContext.BaseDirectory, "appsettings.json");

        if (File.Exists(path))
        {
            using var stream = File.OpenRead(path);
            using var doc = JsonDocument.Parse(stream);

            if (doc.RootElement.TryGetProperty("Database", out var dbSection))
            {
                if (dbSection.TryGetProperty("Provider", out var providerProp) &&
                    providerProp.ValueKind == JsonValueKind.String &&
                    Enum.TryParse<DatabaseProvider>(providerProp.GetString(), ignoreCase: true, out var parsedProvider))
                {
                    options.Provider = parsedProvider;
                }

                if (dbSection.TryGetProperty("SqliteConnectionString", out var sqliteProp) &&
                    sqliteProp.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(sqliteProp.GetString()))
                {
                    options.SqliteConnectionString = sqliteProp.GetString()!;
                }

                if (dbSection.TryGetProperty("PostgresConnectionString", out var pgProp) &&
                    pgProp.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(pgProp.GetString()))
                {
                    options.PostgresConnectionString = pgProp.GetString()!;
                }
            }
        }

        var envReader = getEnvironmentVariable ?? Environment.GetEnvironmentVariable;

        var providerOverride = envReader(ProviderEnvVar);
        if (!string.IsNullOrWhiteSpace(providerOverride))
        {
            if (!Enum.TryParse<DatabaseProvider>(providerOverride, ignoreCase: true, out var parsedOverride))
            {
                throw new InvalidOperationException(
                    $"Invalid value '{providerOverride}' for {ProviderEnvVar}. Expected 'Sqlite' or 'Postgres'.");
            }

            options.Provider = parsedOverride;
        }

        var connectionOverride = envReader(ConnectionStringEnvVar);
        if (!string.IsNullOrWhiteSpace(connectionOverride))
        {
            if (options.Provider == DatabaseProvider.Sqlite)
                options.SqliteConnectionString = connectionOverride;
            else
                options.PostgresConnectionString = connectionOverride;
        }

        return options;
    }
}
