using LearningWPF.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace LearningWPF.Data;

public class GameDbContext : DbContext
{
    public GameDbContext(DbContextOptions<GameDbContext> options) : base(options)
    {
    }

    public DbSet<UserEntity> Users => Set<UserEntity>();
    public DbSet<GameAccountEntity> GameAccounts => Set<GameAccountEntity>();
    public DbSet<GameRecordEntity> Records => Set<GameRecordEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<UserEntity>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(u => u.Id);

            entity.Property(u => u.Id)
                .HasColumnName("id")
                .ValueGeneratedOnAdd();

            entity.Property(u => u.Name)
                .HasColumnName("name")
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(u => u.Login)
                .HasColumnName("login")
                .IsRequired()
                .HasMaxLength(64);

            entity.Property(u => u.NormalizedLogin)
                .HasColumnName("normalized_login")
                .IsRequired()
                .HasMaxLength(64);

            entity.Property(u => u.PasswordHash)
                .HasColumnName("password_hash")
                .IsRequired()
                .HasMaxLength(256);

            entity.Property(u => u.CreatedAtUtc)
                .HasColumnName("created_at_utc")
                .IsRequired();

            entity.HasIndex(u => u.NormalizedLogin)
                .IsUnique()
                .HasDatabaseName("ux_users_normalized_login");
        });

        modelBuilder.Entity<GameAccountEntity>(entity =>
        {
            entity.ToTable("game_accounts");
            entity.HasKey(a => a.Id);

            entity.Property(a => a.Id)
                .HasColumnName("id")
                .ValueGeneratedOnAdd();

            entity.Property(a => a.UserId)
                .HasColumnName("user_id")
                .IsRequired();

            entity.Property(a => a.NickName)
                .HasColumnName("nick_name")
                .IsRequired()
                .HasMaxLength(64);

            entity.Property(a => a.NormalizedNickName)
                .HasColumnName("normalized_nick_name")
                .IsRequired()
                .HasMaxLength(64);

            entity.Property(a => a.AccountLevel)
                .HasColumnName("account_level")
                .HasDefaultValue(1)
                .IsRequired();

            entity.Property(a => a.CreatedAtUtc)
                .HasColumnName("created_at_utc")
                .IsRequired();

            entity.HasOne(a => a.User)
                .WithMany(u => u.GameAccounts)
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(a => new { a.UserId, a.NormalizedNickName })
                .IsUnique()
                .HasDatabaseName("ux_game_accounts_user_nickname");
        });

        modelBuilder.Entity<GameRecordEntity>(entity =>
        {
            entity.ToTable("records");
            entity.HasKey(r => r.Id);

            entity.Property(r => r.Id)
                .HasColumnName("id")
                .ValueGeneratedOnAdd();

            entity.Property(r => r.AccountId)
                .HasColumnName("account_id")
                .IsRequired();

            entity.Property(r => r.Score)
                .HasColumnName("score")
                .IsRequired();

            entity.Property(r => r.MapNumber)
                .HasColumnName("map_number")
                .IsRequired();

            entity.Property(r => r.ScoreDateUtc)
                .HasColumnName("score_date_utc")
                .IsRequired();

            entity.HasOne(r => r.Account)
                .WithMany(a => a.Records)
                .HasForeignKey(r => r.AccountId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(r => new { r.MapNumber, r.Score })
                .HasDatabaseName("ix_records_map_score");

            entity.HasIndex(r => new { r.AccountId, r.MapNumber, r.Score })
                .HasDatabaseName("ix_records_account_map_score");
        });
    }
}
