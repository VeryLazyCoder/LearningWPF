using System.Data;
using LearningWPF.Data.Models;
using LearningWPF.Data.Security;
using LearningWPF.Data.Services;
using LearningWPF.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LearningWPF.Tests;

public class RecordsServiceTests
{
    private static (AuthService Auth, RecordsService Records) CreateServices(SqliteTestDatabase db) =>
        (new AuthService(db.ContextFactory, new Pbkdf2PasswordHasher(iterations: 10_000)),
         new RecordsService(db.ContextFactory));

    [Fact]
    public async Task EmptyDatabase_ReturnsEmptyList_WithoutCrashing()
    {
        using var db = new SqliteTestDatabase();
        var (_, records) = CreateServices(db);

        var top = await records.GetTopRecordsAsync(mapNumber: 1, scope: RecordFilterScope.Global);

        Assert.Empty(top);
    }

    [Fact]
    public async Task SaveRecord_UpdatesLevelAtomically_OnlyWhenLevelUpIsTrue()
    {
        using var db = new SqliteTestDatabase();
        var (auth, records) = CreateServices(db);

        var user = await auth.SignUpAsync("Hero", "hero", "pass");
        var account = await auth.CreateAccountAsync(user.Id, "Runner");

        var noLevelUp = await records.SaveRecordAsync(account.Id, mapNumber: 1, score: 115, levelUp: false);
        Assert.Equal(1, noLevelUp.UpdatedAccountLevel);

        var leveledUp = await records.SaveRecordAsync(account.Id, mapNumber: 1, score: 80, levelUp: true);
        Assert.Equal(2, leveledUp.UpdatedAccountLevel);
        Assert.True(leveledUp.RecordId > noLevelUp.RecordId);

        var reloadedAccounts = await auth.GetAccountsAsync(user.Id);
        Assert.Equal(2, reloadedAccounts.Single().Level);
    }

    [Fact]
    public async Task GetTopRecords_FiltersByScopeAndMap_AndSortsAscendingWithLimit()
    {
        using var db = new SqliteTestDatabase();
        var (auth, records) = CreateServices(db);

        var user1 = await auth.SignUpAsync("Alice", "alice", "pass1");
        var user2 = await auth.SignUpAsync("Bob", "bob", "pass2");

        var aliceMain = await auth.CreateAccountAsync(user1.Id, "AliceMain");
        var aliceAlt = await auth.CreateAccountAsync(user1.Id, "AliceAlt");
        var bobAcc = await auth.CreateAccountAsync(user2.Id, "BobRunner");

        var baseDate = new DateTime(2026, 6, 15, 12, 0, 0, DateTimeKind.Utc);

        await records.SaveRecordAsync(aliceMain.Id, mapNumber: 1, score: 90, levelUp: false, baseDate);
        await records.SaveRecordAsync(aliceMain.Id, mapNumber: 1, score: 50, levelUp: true, baseDate.AddMinutes(5));
        await records.SaveRecordAsync(aliceAlt.Id, mapNumber: 1, score: 40, levelUp: false, baseDate.AddMinutes(10));
        await records.SaveRecordAsync(bobAcc.Id, mapNumber: 1, score: 30, levelUp: false, baseDate.AddMinutes(15));
        // Different map — must not leak into map 1 queries
        await records.SaveRecordAsync(bobAcc.Id, mapNumber: 2, score: 10, levelUp: false, baseDate.AddMinutes(20));

        var currentAccountRecords = await records.GetTopRecordsAsync(
            mapNumber: 1,
            scope: RecordFilterScope.CurrentAccount,
            accountId: aliceMain.Id);

        Assert.Equal(new[] { 50, 90 }, currentAccountRecords.Select(r => r.Score).ToArray());
        Assert.All(currentAccountRecords, r => Assert.Equal("AliceMain", r.NickName));
        Assert.All(currentAccountRecords, r => Assert.Equal(2, r.AccountLevel));

        var allUserRecords = await records.GetTopRecordsAsync(
            mapNumber: 1,
            scope: RecordFilterScope.AllUserAccounts,
            userId: user1.Id);

        Assert.Equal(new[] { 40, 50, 90 }, allUserRecords.Select(r => r.Score).ToArray());

        var globalTop2 = await records.GetTopRecordsAsync(
            mapNumber: 1,
            scope: RecordFilterScope.Global,
            limit: 2);

        Assert.Equal(2, globalTop2.Count);
        Assert.Equal(new[] { 30, 40 }, globalTop2.Select(r => r.Score).ToArray());
        Assert.Equal("BobRunner", globalTop2[0].NickName);
    }

    [Fact]
    public async Task SaveRecord_RejectsInvalidAccountOrNegativeScore()
    {
        using var db = new SqliteTestDatabase();
        var (auth, records) = CreateServices(db);

        var user = await auth.SignUpAsync("Test", "test", "pass");
        var account = await auth.CreateAccountAsync(user.Id, "Acc");

        await Assert.ThrowsAsync<DataException>(() =>
            records.SaveRecordAsync(accountId: 999_999, mapNumber: 1, score: 50, levelUp: false));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            records.SaveRecordAsync(account.Id, mapNumber: 1, score: -5, levelUp: false));
    }

    [Fact]
    public async Task DeletingUser_CascadesToAccountsAndRecords()
    {
        using var db = new SqliteTestDatabase();
        var (auth, records) = CreateServices(db);

        var user = await auth.SignUpAsync("Temp", "temp_user", "pass");
        var account = await auth.CreateAccountAsync(user.Id, "TempHero");
        await records.SaveRecordAsync(account.Id, mapNumber: 1, score: 65, levelUp: false);

        await using (var context = db.CreateContext())
        {
            var entity = await context.Users.SingleAsync(u => u.Id == user.Id);
            context.Users.Remove(entity);
            await context.SaveChangesAsync();
        }

        await using (var verifyContext = db.CreateContext())
        {
            Assert.Empty(await verifyContext.GameAccounts.ToListAsync());
            Assert.Empty(await verifyContext.Records.ToListAsync());
        }
    }
}
