namespace LearningWPF.Data.Models;

public enum RecordFilterScope
{
    CurrentAccount,
    AllUserAccounts,
    Global
}

public sealed record AuthenticatedUser(int Id, string Name, string Login);

public sealed record GameAccountDto(int Id, int UserId, string NickName, int Level);

public sealed record RecordEntryDto(
    int Id,
    string NickName,
    int AccountLevel,
    int MapNumber,
    int Score,
    DateTime ScoreDateUtc);

public sealed record SaveRecordResult(int RecordId, int UpdatedAccountLevel);
