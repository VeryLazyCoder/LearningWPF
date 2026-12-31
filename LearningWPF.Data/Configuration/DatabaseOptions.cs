namespace LearningWPF.Data.Configuration;

public sealed class DatabaseOptions
{
    public DatabaseProvider Provider { get; set; } = DatabaseProvider.Sqlite;
    public string SqliteConnectionString { get; set; } = "Data Source=data/brodilka.db";
    public string PostgresConnectionString { get; set; } = string.Empty;

    public string GetActiveConnectionString() => Provider switch
    {
        DatabaseProvider.Sqlite => SqliteConnectionString,
        DatabaseProvider.Postgres => PostgresConnectionString,
        _ => throw new InvalidOperationException($"Unsupported database provider: {Provider}")
    };
}
