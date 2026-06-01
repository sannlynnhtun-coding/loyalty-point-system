using System;

namespace LoyaltySystem.Database.AppDbContextModels;

public partial class RewardStockAdjustment
{
    public long Id { get; set; }

    public Guid RewardId { get; set; }

    public int QuantityDelta { get; set; }

    public string Reason { get; set; } = null!;

    public Guid? AdjustedByAdminUserId { get; set; }

    public DateTime? AdjustedAt { get; set; }

    public virtual AdminUser? AdjustedByAdminUser { get; set; }

    public virtual LoyaltyReward Reward { get; set; } = null!;
}
