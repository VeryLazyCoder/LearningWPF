using System.Data;
using LearningWPF.Data.Entities;
using LearningWPF.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace LearningWPF.Data.Services;

public sealed class RecordsService : IRecordsService
{
    private readonly IDbContextFactory<GameDbContext> _contextFactory;

    public RecordsService(IDbContextFactory<GameDbContext> contextFactory)
    {
        _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
    }

    public async Task<IReadOnlyList<RecordEntryDto>> GetTopRecordsAsync(
        int mapNumber,
        RecordFilterScope scope,
        int? userId = null,
        int? accountId = null,
        int limit = 10,
        CancellationToken cancellationToken = default)
    {
        if (limit <= 0)
            throw new ArgumentOutOfRangeException(nameof(limit), "Limit must be positive.");

        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

        IQueryable<GameRecordEntity> query = context.Records
            .AsNoTracking()
            .Where(r => r.MapNumber == mapNumber);

        switch (scope)
        {
            case RecordFilterScope.CurrentAccount:
                if (accountId is null)
                    throw new ArgumentException("AccountId is required for CurrentAccount filter.", nameof(accountId));
                query = query.Where(r => r.AccountId == accountId.Value);
                break;

            case RecordFilterScope.AllUserAccounts:
                if (userId is null)
                    throw new ArgumentException("UserId is required for AllUserAccounts filter.", nameof(userId));
                query = query.Where(r => r.Account.UserId == userId.Value);
                break;

            case RecordFilterScope.Global:
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(scope), scope, "Unknown record filter scope.");
        }

        return await query
            .OrderBy(r => r.Score)
            .ThenBy(r => r.ScoreDateUtc)
            .Take(limit)
            .Select(r => new RecordEntryDto(
                r.Id,
                r.Account.NickName,
                r.Account.AccountLevel,
                r.MapNumber,
                r.Score,
                r.ScoreDateUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<SaveRecordResult> SaveRecordAsync(
        int accountId,
        int mapNumber,
        int score,
        bool levelUp,
        DateTime? scoreDateUtc = null,
        CancellationToken cancellationToken = default)
    {
        if (score < 0)
            throw new ArgumentOutOfRangeException(nameof(score), "Score cannot be negative.");

        var normalizedDate = scoreDateUtc.HasValue
            ? NormalizeUtc(scoreDateUtc.Value)
            : DateTime.UtcNow;

        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var account = await context.GameAccounts
            .FirstOrDefaultAsync(a => a.Id == accountId, cancellationToken);

        if (account is null)
            throw new DataException("Игровой аккаунт не найден.");

        var record = new GameRecordEntity
        {
            AccountId = accountId,
            MapNumber = mapNumber,
            Score = score,
            ScoreDateUtc = normalizedDate
        };

        context.Records.Add(record);

        if (levelUp)
        {
            account.AccountLevel++;
        }

        await context.SaveChangesAsync(cancellationToken);

        return new SaveRecordResult(record.Id, account.AccountLevel);
    }

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
