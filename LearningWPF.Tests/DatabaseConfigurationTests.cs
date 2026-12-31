using LearningWPF.Data;
using LearningWPF.Data.Configuration;
using LearningWPF.Data.Models;
using LearningWPF.Data.Security;
using LearningWPF.Data.Services;
using Microsoft.EntityFrameworkCore;

namespace LearningWPF.Tests;

public class DatabaseConfigurationTests
{
    [Fact]
    public void Loader_DefaultsToSqlite_WhenConfigFileDoesNotExist()
    {
        var missingPath = Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.json");

        var options = DatabaseOptionsLoader.Load(missingPath, _ => null);

        Assert.Equal(DatabaseProvider.Sqlite, options.Provider);
        Assert.Contains("brodilka.db", options.SqliteConnectionString, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Loader_ReadsJsonAndAppliesEnvironmentOverrides()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"appsettings-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(tempFile, """
                {
                  "Database": {
                    "Provider": "Sqlite",
                    "SqliteConnectionString": "Data Source=local.db",
                    "PostgresConnectionString": "Host=localhost;Port=5432;Database=brodilka;Username=brodilka;Password=dev"
                  }
                }
                """);

            var fromJson = DatabaseOptionsLoader.Load(tempFile, _ => null);
            Assert.Equal(DatabaseProvider.Sqlite, fromJson.Provider);
            Assert.Equal("Data Source=local.db", fromJson.SqliteConnectionString);

            var envVars = new Dictionary<string, string?>
            {
                [DatabaseOptionsLoader.ProviderEnvVar] = "Postgres",
                [DatabaseOptionsLoader.ConnectionStringEnvVar] = "Host=db;Port=5432;Database=prod;Username=u;Password=p"
            };

            var overridden = DatabaseOptionsLoader.Load(tempFile, key => envVars.GetValueOrDefault(key));
            Assert.Equal(DatabaseProvider.Postgres, overridden.Provider);
            Assert.Equal("Host=db;Port=5432;Database=prod;Username=u;Password=p", overridden.PostgresConnectionString);
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void Factory_BuildsNpgsqlOptions_WhenPostgresProviderConfigured()
    {
        var options = new DatabaseOptions
        {
            Provider = DatabaseProvider.Postgres,
            PostgresConnectionString = "Host=localhost;Port=5432;Database=brodilka;Username=brodilka;Password=test"
        };

        var dbOptions = GameDbContextFactory.BuildOptions(options);

        using var context = new GameDbContext(dbOptions);
        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", context.Database.ProviderName);
    }

    [Fact]
    public async Task SqliteFileDatabase_CreatesDirectoryAndPersistsDataAcrossFactories()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"brodilka-db-test-{Guid.NewGuid():N}");
        try
        {
            var options = new DatabaseOptions
            {
                Provider = DatabaseProvider.Sqlite,
                SqliteConnectionString = "Data Source=nested/brodilka.db"
            };

            var factory1 = new GameDbContextFactory(options, baseDirectory: tempRoot);
            await factory1.EnsureDatabaseReadyAsync();

            var auth1 = new AuthService(factory1, new Pbkdf2PasswordHasher(iterations: 10_000));
            var records1 = new RecordsService(factory1);

            var user = await auth1.SignUpAsync("Persistent", "persist_login", "pass123");
            var account = await auth1.CreateAccountAsync(user.Id, "DiskHero");
            await records1.SaveRecordAsync(account.Id, mapNumber: 3, score: 120, levelUp: true);

            // Clear SQLite pool and open from a completely fresh factory instance
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();

            var expectedFile = Path.Combine(tempRoot, "nested", "brodilka.db");
            Assert.True(File.Exists(expectedFile));

            var factory2 = new GameDbContextFactory(options, baseDirectory: tempRoot);
            var records2 = new RecordsService(factory2);
            var loaded = await records2.GetTopRecordsAsync(mapNumber: 3, scope: RecordFilterScope.Global);

            var entry = Assert.Single(loaded);
            Assert.Equal("DiskHero", entry.NickName);
            Assert.Equal(2, entry.AccountLevel);
            Assert.Equal(120, entry.Score);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            if (Directory.Exists(tempRoot))
                Directory.Delete(tempRoot, recursive: true);
        }
    }
}
