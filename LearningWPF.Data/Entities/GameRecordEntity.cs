namespace LearningWPF.Data.Entities;

public class GameRecordEntity
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    public int Score { get; set; }
    public int MapNumber { get; set; }
    public DateTime ScoreDateUtc { get; set; } = DateTime.UtcNow;

    public GameAccountEntity Account { get; set; } = null!;
}
