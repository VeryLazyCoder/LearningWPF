using System.Data;
using LearningWPF.Data.Security;
using LearningWPF.Data.Services;
using LearningWPF.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LearningWPF.Tests;

public class AuthServiceTests
{
    private static AuthService CreateService(SqliteTestDatabase db) =>
        new(db.ContextFactory, new Pbkdf2PasswordHasher(iterations: 10_000));

    [Fact]
    public async Task SignUpAndSignIn_StoresHashedPassword_AndAuthenticatesUser()
    {
        using var db = new SqliteTestDatabase();
        var service = CreateService(db);

        var created = await service.SignUpAsync("Иван", "ivan_hero", "MyPass#2026");

        Assert.True(created.Id > 0);
        Assert.Equal("Иван", created.Name);
        Assert.Equal("ivan_hero", created.Login);

        await using (var context = db.CreateContext())
        {
            var storedUser = await context.Users.SingleAsync(u => u.Id == created.Id);
            Assert.NotEqual("MyPass#2026", storedUser.PasswordHash);
            Assert.StartsWith("v1$", storedUser.PasswordHash, StringComparison.Ordinal);
        }

        var signedIn = await service.SignInAsync("IVAN_HERO", "MyPass#2026");
        Assert.Equal(created.Id, signedIn.Id);
        Assert.Equal("Иван", signedIn.Name);
    }

    [Fact]
    public async Task SignUp_RejectsDuplicateLogin_CaseInsensitive()
    {
        using var db = new SqliteTestDatabase();
        var service = CreateService(db);

        await service.SignUpAsync("Alice", "AliceLogin", "pass123");

        await Assert.ThrowsAsync<DataException>(() =>
            service.SignUpAsync("Another Alice", "  alicelogin  ", "pass456"));
    }

    [Theory]
    [InlineData("", "login", "pass")]
    [InlineData("Name", "   ", "pass")]
    [InlineData("Name", "login", "")]
    public async Task SignUp_RejectsMissingRequiredFields(string name, string login, string password)
    {
        using var db = new SqliteTestDatabase();
        var service = CreateService(db);

        await Assert.ThrowsAsync<DataException>(() => service.SignUpAsync(name, login, password));
    }

    [Fact]
    public async Task SignIn_Fails_ForWrongPasswordOrUnknownLogin()
    {
        using var db = new SqliteTestDatabase();
        var service = CreateService(db);

        await service.SignUpAsync("Bob", "bob", "secret");

        await Assert.ThrowsAsync<DataException>(() => service.SignInAsync("bob", "wrong"));
        await Assert.ThrowsAsync<DataException>(() => service.SignInAsync("nonexistent", "secret"));
    }

    [Fact]
    public async Task SqlInjectionPayloads_AreTreatedAsPlainText_AndCannotBypassAuth()
    {
        using var db = new SqliteTestDatabase();
        var service = CreateService(db);

        await service.SignUpAsync("Admin", "admin", "StrongPassword!");

        // Attempt classic auth bypass
        await Assert.ThrowsAsync<DataException>(() =>
            service.SignInAsync("' OR 1=1 --", "anything"));

        // Attempt destructive injection during sign-up
        const string hostileLogin = "evil'; DROP TABLE users; --";
        var created = await service.SignUpAsync("Robert'); DROP TABLE users;--", hostileLogin, "pass123");

        Assert.Equal(hostileLogin, created.Login);

        // Verify table and original admin user are still intact
        var admin = await service.SignInAsync("admin", "StrongPassword!");
        Assert.Equal("Admin", admin.Name);
    }

    [Fact]
    public async Task CreateAndGetAccounts_IsolatesUsers_AndStartsAtLevelOne()
    {
        using var db = new SqliteTestDatabase();
        var service = CreateService(db);

        var user1 = await service.SignUpAsync("User One", "user1", "pass1");
        var user2 = await service.SignUpAsync("User Two", "user2", "pass2");

        var acc1 = await service.CreateAccountAsync(user1.Id, "Knight");
        var acc2 = await service.CreateAccountAsync(user1.Id, "Mage");
        var acc3 = await service.CreateAccountAsync(user2.Id, "Knight"); // Same nick allowed for another user

        Assert.Equal(1, acc1.Level);
        Assert.Equal(1, acc2.Level);
        Assert.NotEqual(acc1.Id, acc2.Id);
        Assert.Equal("Knight", acc3.NickName);

        var user1Accounts = await service.GetAccountsAsync(user1.Id);
        var user2Accounts = await service.GetAccountsAsync(user2.Id);

        Assert.Equal(2, user1Accounts.Count);
        Assert.Contains(user1Accounts, a => a.NickName == "Knight");
        Assert.Contains(user1Accounts, a => a.NickName == "Mage");

        Assert.Single(user2Accounts);
        Assert.Equal(acc3.Id, user2Accounts[0].Id);
    }

    [Fact]
    public async Task CreateAccount_RejectsDuplicateNicknameForSameUser_AndUnknownUser()
    {
        using var db = new SqliteTestDatabase();
        var service = CreateService(db);

        var user = await service.SignUpAsync("Player", "player1", "pass1");
        await service.CreateAccountAsync(user.Id, "Paladin");

        await Assert.ThrowsAsync<DataException>(() =>
            service.CreateAccountAsync(user.Id, "paladin"));

        await Assert.ThrowsAsync<DataException>(() =>
            service.CreateAccountAsync(999_999, "Ghost"));
    }
}
