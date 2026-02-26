using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Database.AppDbContextModels;

public partial class AppDbContext : DbContext
{
    public AppDbContext()
    {
    }

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<LoyaltyAccount> LoyaltyAccounts { get; set; }

    public virtual DbSet<LoyaltyLedger> LoyaltyLedgers { get; set; }

    public virtual DbSet<LoyaltyRedemption> LoyaltyRedemptions { get; set; }

    public virtual DbSet<LoyaltyReward> LoyaltyRewards { get; set; }

    public virtual DbSet<LoyaltyRule> LoyaltyRules { get; set; }

    public virtual DbSet<LoyaltySystem> LoyaltySystems { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseSqlServer("REMOVED");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LoyaltyAccount>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__LoyaltyA__3214EC07ACF61DDD");

            entity.HasIndex(e => e.Email, "IX_LoyaltyAccounts_Email");

            entity.HasIndex(e => e.Mobile, "IX_LoyaltyAccounts_Mobile");

            entity.HasIndex(e => new { e.SystemId, e.ExternalUserId }, "UQ_UserPerSystem").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.CurrentBalance).HasDefaultValue(0);
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.Property(e => e.ExternalUserId).HasMaxLength(100);
            entity.Property(e => e.LifetimePoints).HasDefaultValue(0);
            entity.Property(e => e.Mobile).HasMaxLength(20);
            entity.Property(e => e.SystemId).HasMaxLength(50);
            entity.Property(e => e.Tier)
                .HasMaxLength(20)
                .HasDefaultValue("Bronze");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.System).WithMany(p => p.LoyaltyAccounts)
                .HasForeignKey(d => d.SystemId)
                .HasConstraintName("FK__LoyaltyAc__Syste__5441852A");
        });

        modelBuilder.Entity<LoyaltyLedger>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__LoyaltyL__3214EC073D1611CA");

            entity.ToTable("LoyaltyLedger");

            entity.HasIndex(e => e.AccountId, "IX_Ledger_Account");

            entity.HasIndex(e => e.ExpiryDate, "IX_Ledger_Expiry").HasFilter("([PointDelta]>(0))");

            entity.HasIndex(e => new { e.AccountId, e.EventKey, e.ReferenceId }, "UQ_Ledger_Reference").IsUnique();

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Description).HasMaxLength(255);
            entity.Property(e => e.EventKey).HasMaxLength(50);
            entity.Property(e => e.IsExpired).HasDefaultValue(false);
            entity.Property(e => e.ReferenceId).HasMaxLength(100);
            entity.Property(e => e.RemainingPoints).HasDefaultValue(0);

            entity.HasOne(d => d.Account).WithMany(p => p.LoyaltyLedgers)
                .HasForeignKey(d => d.AccountId)
                .HasConstraintName("FK__LoyaltyLe__Accou__5AEE82B9");
        });

        modelBuilder.Entity<LoyaltyRedemption>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__LoyaltyR__3214EC07FF0D0E7B");

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.RedeemedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("Pending");

            entity.HasOne(d => d.Account).WithMany(p => p.LoyaltyRedemptions)
                .HasForeignKey(d => d.AccountId)
                .HasConstraintName("FK__LoyaltyRe__Accou__656C112C");

            entity.HasOne(d => d.Reward).WithMany(p => p.LoyaltyRedemptions)
                .HasForeignKey(d => d.RewardId)
                .HasConstraintName("FK__LoyaltyRe__Rewar__66603565");
        });

        modelBuilder.Entity<LoyaltyReward>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__LoyaltyR__3214EC07992FA067");

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.StockQuantity).HasDefaultValue(0);
            entity.Property(e => e.SystemId).HasMaxLength(50);

            entity.HasOne(d => d.System).WithMany(p => p.LoyaltyRewards)
                .HasForeignKey(d => d.SystemId)
                .HasConstraintName("FK__LoyaltyRe__Syste__5FB337D6");
        });

        modelBuilder.Entity<LoyaltyRule>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__LoyaltyR__3214EC0785B2EF7D");

            entity.HasIndex(e => new { e.SystemId, e.EventKey }, "UQ_SystemEvent").IsUnique();

            entity.Property(e => e.CalculationType).HasMaxLength(20);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.EventKey).HasMaxLength(50);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.SystemId).HasMaxLength(50);
            entity.Property(e => e.Value).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.System).WithMany(p => p.LoyaltyRules)
                .HasForeignKey(d => d.SystemId)
                .HasConstraintName("FK__LoyaltyRu__Syste__4E88ABD4");
        });

        modelBuilder.Entity<LoyaltySystem>(entity =>
        {
            entity.HasKey(e => e.SystemId).HasName("PK__LoyaltyS__9394F68AAFC9EB79");

            entity.Property(e => e.SystemId).HasMaxLength(50);
            entity.Property(e => e.ApiKey).HasDefaultValueSql("(newid())");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.DisplayName).HasMaxLength(100);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
