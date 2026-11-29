using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Database.AppDbContextModels;

public partial class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AdminUser> AdminUsers { get; set; }

    public virtual DbSet<LoyaltyAccount> LoyaltyAccounts { get; set; }

    public virtual DbSet<LoyaltyLedger> LoyaltyLedgers { get; set; }

    public virtual DbSet<LoyaltyRedemption> LoyaltyRedemptions { get; set; }

    public virtual DbSet<LoyaltyReward> LoyaltyRewards { get; set; }

    public virtual DbSet<LoyaltyRule> LoyaltyRules { get; set; }

    public virtual DbSet<LoyaltySystem> LoyaltySystems { get; set; }

    public virtual DbSet<RewardStockAdjustment> RewardStockAdjustments { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var mysql = Database.IsMySql();
        var timestamp = mysql ? "CURRENT_TIMESTAMP(3)" : "CURRENT_TIMESTAMP";
        var uuid = mysql ? "(UUID())" :
            "(upper(hex(randomblob(4)) || '-' || hex(randomblob(2)) || '-4' || substr(hex(randomblob(2)), 2) || '-8' || substr(hex(randomblob(2)), 2) || '-' || hex(randomblob(6))))";

        if (mysql)
            modelBuilder.HasCharSet("utf8mb4").UseCollation("utf8mb4_unicode_ci");

        modelBuilder.Entity<AdminUser>(entity =>
        {
            entity.ToTable("admin_users");

            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.HasIndex(e => e.Username, "uq_admin_users_username").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql(uuid);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql(timestamp);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.PasswordHash).HasMaxLength(500);
            entity.Property(e => e.Role).HasMaxLength(20);
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql(timestamp);
            entity.Property(e => e.Username).HasMaxLength(100);
        });

        modelBuilder.Entity<LoyaltyAccount>(entity =>
        {
            entity.ToTable("loyalty_accounts");

            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.HasIndex(e => e.Email, "ix_loyalty_accounts_email");

            entity.HasIndex(e => e.FullName, "ix_loyalty_accounts_full_name");

            entity.HasIndex(e => e.Mobile, "ix_loyalty_accounts_mobile");

            entity.HasIndex(e => new { e.SystemId, e.ExternalUserId }, "uq_user_per_system").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql(uuid);
            entity.Property(e => e.CurrentBalance).HasDefaultValue(0);
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.Property(e => e.ExternalUserId).HasMaxLength(100);
            entity.Property(e => e.FullName).HasMaxLength(150);
            entity.Property(e => e.LifetimePoints).HasDefaultValue(0);
            entity.Property(e => e.Mobile).HasMaxLength(20);
            entity.Property(e => e.SystemId).HasMaxLength(50);
            entity.Property(e => e.Tier)
                .HasMaxLength(20)
                .HasDefaultValue("Bronze");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql(timestamp);

            entity.HasOne(d => d.System).WithMany(p => p.LoyaltyAccounts)
                .HasForeignKey(d => d.SystemId)
                .HasConstraintName("fk_loyalty_accounts_loyalty_systems");
        });

        modelBuilder.Entity<LoyaltyLedger>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("loyalty_ledger");

            entity.HasIndex(e => e.AccountId, "ix_ledger_account");

            entity.HasIndex(e => new { e.ExpiryDate, e.PointDelta }, "ix_ledger_expiry");

            entity.HasIndex(e => new { e.AccountId, e.EventKey, e.ReferenceId }, "uq_ledger_reference")
                .IsUnique();

            entity.Property(e => e.CreatedAt).HasDefaultValueSql(timestamp);
            entity.Property(e => e.Description).HasMaxLength(255);
            entity.Property(e => e.EventKey).HasMaxLength(50);
            entity.Property(e => e.IsExpired).HasDefaultValue(false);
            entity.Property(e => e.ReferenceId).HasMaxLength(100);
            entity.Property(e => e.RemainingPoints).HasDefaultValue(0);

            entity.HasOne(d => d.Account).WithMany(p => p.LoyaltyLedgers)
                .HasForeignKey(d => d.AccountId)
                .HasConstraintName("fk_loyalty_ledger_loyalty_accounts");
        });

        modelBuilder.Entity<LoyaltyRedemption>(entity =>
        {
            entity.ToTable("loyalty_redemptions");

            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.HasIndex(e => e.HandledBy, "ix_loyalty_redemptions_handled_by");

            entity.Property(e => e.Id).HasDefaultValueSql(uuid);
            entity.Property(e => e.CancelReason).HasMaxLength(500);
            entity.Property(e => e.HandledBy).HasMaxLength(100);
            entity.Property(e => e.HandledAt).HasColumnType(mysql ? "datetime(3)" : "TEXT");
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.RedeemedAt).HasDefaultValueSql(timestamp);
            entity.Property(e => e.StaffNote).HasMaxLength(500);
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("Pending");

            entity.HasOne(d => d.Account).WithMany(p => p.LoyaltyRedemptions)
                .HasForeignKey(d => d.AccountId)
                .HasConstraintName("fk_loyalty_redemptions_loyalty_accounts");

            entity.HasOne(d => d.Reward).WithMany(p => p.LoyaltyRedemptions)
                .HasForeignKey(d => d.RewardId)
                .HasConstraintName("fk_loyalty_redemptions_loyalty_rewards");
        });

        modelBuilder.Entity<LoyaltyReward>(entity =>
        {
            entity.ToTable("loyalty_rewards");

            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.Property(e => e.Id).HasDefaultValueSql(uuid);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.StockQuantity).HasDefaultValue(0);
            entity.Property(e => e.SystemId).HasMaxLength(50);

            entity.HasOne(d => d.System).WithMany(p => p.LoyaltyRewards)
                .HasForeignKey(d => d.SystemId)
                .HasConstraintName("fk_loyalty_rewards_loyalty_systems");
        });

        modelBuilder.Entity<LoyaltyRule>(entity =>
        {
            entity.ToTable("loyalty_rules");

            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.HasIndex(e => new { e.SystemId, e.EventKey }, "ix_loyalty_rules_system_event");
            if (mysql)
            {
                entity.Property<string>("PublishedEventKey")
                    .HasMaxLength(50)
                    .HasComputedColumnSql("CASE WHEN `status` = 'Published' THEN `event_key` ELSE NULL END", stored: true);
                entity.HasIndex(new[] { nameof(LoyaltyRule.SystemId), "PublishedEventKey" }, "uq_loyalty_rules_published")
                    .IsUnique();
            }
            else
            {
                entity.HasIndex(e => new { e.SystemId, e.EventKey }, "uq_loyalty_rules_published")
                    .HasFilter("status = 'Published'")
                    .IsUnique();
            }

            entity.Property(e => e.CalculationType).HasMaxLength(20);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.EventKey).HasMaxLength(50);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.PublishedAt).HasColumnType(mysql ? "datetime(3)" : "TEXT");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("Draft");
            entity.Property(e => e.SystemId).HasMaxLength(50);
            entity.Property(e => e.Value).HasPrecision(18, 2);

            entity.HasOne(d => d.System).WithMany(p => p.LoyaltyRules)
                .HasForeignKey(d => d.SystemId)
                .HasConstraintName("fk_loyalty_rules_loyalty_systems");
        });

        modelBuilder.Entity<LoyaltySystem>(entity =>
        {
            entity.ToTable("loyalty_systems");

            entity.HasKey(e => e.SystemId).HasName("PRIMARY");

            entity.Property(e => e.SystemId).HasMaxLength(50);
            entity.Property(e => e.ApiKey).HasDefaultValueSql(uuid);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql(timestamp);
            entity.Property(e => e.DisplayName).HasMaxLength(100);
            entity.Property(e => e.LastApiKeyRotatedAt).HasColumnType(mysql ? "datetime(3)" : "TEXT");
            entity.Ignore(e => e.Password);
        });

        modelBuilder.Entity<RewardStockAdjustment>(entity =>
        {
            entity.ToTable("reward_stock_adjustments");

            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.HasIndex(e => e.AdjustedAt, "ix_reward_stock_adjustments_adjusted_at");
            entity.HasIndex(e => e.RewardId, "ix_reward_stock_adjustments_reward_id");

            entity.Property(e => e.AdjustedAt).HasDefaultValueSql(timestamp);
            entity.Property(e => e.Reason).HasMaxLength(500);

            entity.HasOne(d => d.AdjustedByAdminUser).WithMany(p => p.RewardStockAdjustments)
                .HasForeignKey(d => d.AdjustedByAdminUserId)
                .HasConstraintName("fk_reward_stock_adjustments_admin_users");

            entity.HasOne(d => d.Reward).WithMany(p => p.RewardStockAdjustments)
                .HasForeignKey(d => d.RewardId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_reward_stock_adjustments_loyalty_rewards");
        });

        foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(entityType => entityType.GetProperties()))
        {
            property.SetColumnName(ToSnakeCase(property.Name));
        }

        OnModelCreatingPartial(modelBuilder);
    }

    private static string ToSnakeCase(string value)
    {
        var result = new StringBuilder(value.Length + 8);

        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (char.IsUpper(character) && index > 0)
            {
                var previousIsLowerOrDigit = char.IsLower(value[index - 1]) || char.IsDigit(value[index - 1]);
                var nextIsLower = index + 1 < value.Length && char.IsLower(value[index + 1]);
                if (previousIsLowerOrDigit || nextIsLower)
                {
                    result.Append('_');
                }
            }

            result.Append(char.ToLowerInvariant(character));
        }

        return result.ToString();
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
