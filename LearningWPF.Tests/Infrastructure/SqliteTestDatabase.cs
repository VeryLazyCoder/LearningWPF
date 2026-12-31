using LearningWPF.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LearningWPF.Tests.Infrastructure;

public sealed class SqliteTestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;

    public GameDbContextFactory ContextFactory { get; }

    public SqliteTestDatabase()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        using (var pragmaCommand = _connection.CreateCommand())
        {
            pragmaCommand.CommandText = "PRAGMA foreign_keys = ON;";
            pragmaCommand.ExecuteNonQuery();
        }

        var options = new DbContextOptionsBuilder<GameDbContext>()
            .UseSqlite(_connection)
            .Options;

        ContextFactory = new GameDbContextFactory(options);
        ContextFactory.EnsureDatabaseReady();
    }

    public GameDbContext CreateContext() => ContextFactory.CreateDbContext();

    public void Dispose()
    {
        _connection.Dispose();
    }
}
