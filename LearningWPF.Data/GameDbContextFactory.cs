using LearningWPF.Data.Configuration;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LearningWPF.Data;

public sealed class GameDbContextFactory : IDbContextFactory<GameDbContext>
{
    private readonly DbContextOptions<GameDbContext> _options;

    public GameDbContextFactory(DatabaseOptions databaseOptions, string? baseDirectory = null)
    {
        ArgumentNullException.ThrowIfNull(databaseOptions);
        _options = BuildOptions(databaseOptions, baseDirectory);
    }

    public GameDbContextFactory(DbContextOptions<GameDbContext> options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public GameDbContext CreateDbContext() => new(_options);

    public async Task EnsureDatabaseReadyAsync(CancellationToken cancellationToken = default)
    {
        await using var context = CreateDbContext();
        await context.Database.EnsureCreatedAsync(cancellationToken);
    }

    public void EnsureDatabaseReady()
    {
        using var context = CreateDbContext();
        context.Database.EnsureCreated();
    }

    public static DbContextOptions<GameDbContext> BuildOptions(
        DatabaseOptions databaseOptions,
        string? baseDirectory = null)
    {
        var builder = new DbContextOptionsBuilder<GameDbContext>();
        var connectionString = databaseOptions.GetActiveConnectionString();

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Connection string for provider '{databaseOptions.Provider}' is empty.");
        }

        switch (databaseOptions.Provider)
        {
            case DatabaseProvider.Sqlite:
                var resolvedSqliteCs = PrepareSqliteConnectionString(connectionString, baseDirectory);
                builder.UseSqlite(resolvedSqliteCs);
                break;

            case DatabaseProvider.Postgres:
                builder.UseNpgsql(connectionString);
                break;

            default:
                throw new InvalidOperationException($"Unsupported provider: {databaseOptions.Provider}");
        }

        return builder.Options;
    }

    private static string PrepareSqliteConnectionString(string connectionString, string? baseDirectory)
    {
        var csBuilder = new SqliteConnectionStringBuilder(connectionString);
        var dataSource = csBuilder.DataSource;

        if (string.IsNullOrWhiteSpace(dataSource) ||
            dataSource.Equals(":memory:", StringComparison.OrdinalIgnoreCase) ||
            csBuilder.Mode == SqliteOpenMode.Memory)
        {
            return csBuilder.ConnectionString;
        }

        if (!Path.IsPathRooted(dataSource))
        {
            var root = string.IsNullOrWhiteSpace(baseDirectory) ? AppContext.BaseDirectory : baseDirectory;
            dataSource = Path.Combine(root, dataSource);
            csBuilder.DataSource = dataSource;
        }

        var parentDirectory = Path.GetDirectoryName(dataSource);
        if (!string.IsNullOrWhiteSpace(parentDirectory))
        {
            Directory.CreateDirectory(parentDirectory);
        }

        return csBuilder.ConnectionString;
    }
}
