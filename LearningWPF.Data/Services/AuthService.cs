using System.Data;
using LearningWPF.Data.Entities;
using LearningWPF.Data.Models;
using LearningWPF.Data.Security;
using Microsoft.EntityFrameworkCore;

namespace LearningWPF.Data.Services;

public sealed class AuthService : IAuthService
{
    private readonly IDbContextFactory<GameDbContext> _contextFactory;
    private readonly IPasswordHasher _passwordHasher;

    public AuthService(
        IDbContextFactory<GameDbContext> contextFactory,
        IPasswordHasher? passwordHasher = null)
    {
        _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
        _passwordHasher = passwordHasher ?? new Pbkdf2PasswordHasher();
    }

    public async Task<AuthenticatedUser> SignUpAsync(
        string name,
        string login,
        string password,
        CancellationToken cancellationToken = default)
    {
        var trimmedName = ValidateRequiredText(name, "Имя не может быть пустым.", 100);
        var trimmedLogin = ValidateRequiredText(login, "Логин не может быть пустым.", 64);

        if (string.IsNullOrWhiteSpace(password))
            throw new DataException("Пароль не может быть пустым.");

        var normalizedLogin = Normalize(trimmedLogin);

        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var exists = await context.Users
            .AnyAsync(u => u.NormalizedLogin == normalizedLogin, cancellationToken);

        if (exists)
            throw new DataException("Такой пользователь уже зарегистрирован.");

        var entity = new UserEntity
        {
            Name = trimmedName,
            Login = trimmedLogin,
            NormalizedLogin = normalizedLogin,
            PasswordHash = _passwordHasher.Hash(password),
            CreatedAtUtc = DateTime.UtcNow
        };

        context.Users.Add(entity);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            throw new DataException("Такой пользователь уже зарегистрирован.", ex);
        }

        return new AuthenticatedUser(entity.Id, entity.Name, entity.Login);
    }

    public async Task<AuthenticatedUser> SignInAsync(
        string login,
        string password,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password))
            throw new DataException("Неверный логин или пароль.");

        var normalizedLogin = Normalize(login.Trim());

        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var user = await context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.NormalizedLogin == normalizedLogin, cancellationToken);

        if (user is null || !_passwordHasher.Verify(password, user.PasswordHash))
            throw new DataException("Неверный логин или пароль.");

        return new AuthenticatedUser(user.Id, user.Name, user.Login);
    }

    public async Task<IReadOnlyList<GameAccountDto>> GetAccountsAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

        return await context.GameAccounts
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderBy(a => a.Id)
            .Select(a => new GameAccountDto(a.Id, a.UserId, a.NickName, a.AccountLevel))
            .ToListAsync(cancellationToken);
    }

    public async Task<GameAccountDto> CreateAccountAsync(
        int userId,
        string nickName,
        CancellationToken cancellationToken = default)
    {
        var trimmedNick = ValidateRequiredText(nickName, "Никнейм не может быть пустым.", 64);
        var normalizedNick = Normalize(trimmedNick);

        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var userExists = await context.Users
            .AnyAsync(u => u.Id == userId, cancellationToken);

        if (!userExists)
            throw new DataException("Пользователь не найден.");

        var nickExists = await context.GameAccounts
            .AnyAsync(a => a.UserId == userId && a.NormalizedNickName == normalizedNick, cancellationToken);

        if (nickExists)
            throw new DataException("Игровой аккаунт с таким никнеймом уже существует.");

        var account = new GameAccountEntity
        {
            UserId = userId,
            NickName = trimmedNick,
            NormalizedNickName = normalizedNick,
            AccountLevel = 1,
            CreatedAtUtc = DateTime.UtcNow
        };

        context.GameAccounts.Add(account);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            throw new DataException("Не удалось создать игровой аккаунт.", ex);
        }

        return new GameAccountDto(account.Id, account.UserId, account.NickName, account.AccountLevel);
    }

    private static string ValidateRequiredText(string? value, string emptyMessage, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DataException(emptyMessage);

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new DataException($"Длина значения не должна превышать {maxLength} символов.");

        return trimmed;
    }

    private static string Normalize(string value) => value.ToUpperInvariant();
}
