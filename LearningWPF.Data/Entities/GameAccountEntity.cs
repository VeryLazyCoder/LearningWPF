namespace LearningWPF.Data.Entities;

public class GameAccountEntity
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string NickName { get; set; } = string.Empty;
    public string NormalizedNickName { get; set; } = string.Empty;
    public int AccountLevel { get; set; } = 1;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public UserEntity User { get; set; } = null!;
    public ICollection<GameRecordEntity> Records { get; set; } = new List<GameRecordEntity>();
}
