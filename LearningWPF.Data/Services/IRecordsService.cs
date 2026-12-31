using LearningWPF.Data.Models;

namespace LearningWPF.Data.Services;

public interface IRecordsService
{
    Task<IReadOnlyList<RecordEntryDto>> GetTopRecordsAsync(
        int mapNumber,
        RecordFilterScope scope,
        int? userId = null,
        int? accountId = null,
        int limit = 10,
        CancellationToken cancellationToken = default);

    Task<SaveRecordResult> SaveRecordAsync(
        int accountId,
        int mapNumber,
        int score,
        bool levelUp,
        DateTime? scoreDateUtc = null,
        CancellationToken cancellationToken = default);
}
