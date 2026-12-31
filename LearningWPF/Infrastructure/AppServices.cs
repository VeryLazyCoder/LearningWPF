using LearningWPF.Data;
using LearningWPF.Data.Configuration;
using LearningWPF.Data.Security;
using LearningWPF.Data.Services;

namespace LearningWPF.Infrastructure;

public static class AppServices
{
    private static readonly object SyncLock = new();
    private static bool _initialized;

    public static DatabaseOptions DatabaseOptions { get; private set; } = new();
    public static GameDbContextFactory DbContextFactory { get; private set; } = null!;
    public static IAuthService AuthService { get; private set; } = null!;
    public static IRecordsService RecordsService { get; private set; } = null!;

    public static void Initialize()
    {
        lock (SyncLock)
        {
            if (_initialized)
                return;

            DatabaseOptions = DatabaseOptionsLoader.Load();
            DbContextFactory = new GameDbContextFactory(DatabaseOptions);
            DbContextFactory.EnsureDatabaseReady();

            AuthService = new AuthService(DbContextFactory, new Pbkdf2PasswordHasher());
            RecordsService = new RecordsService(DbContextFactory);

            _initialized = true;
        }
    }
}
