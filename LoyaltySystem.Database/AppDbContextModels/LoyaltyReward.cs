using System;
using System.Collections.Generic;

namespace LoyaltySystem.Database.AppDbContextModels;

public partial class LoyaltyReward
{
    public Guid Id { get; set; }

    public string? SystemId { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public int PointCost { get; set; }

    public int? StockQuantity { get; set; }

    public bool? IsActive { get; set; }

    public virtual ICollection<LoyaltyRedemption> LoyaltyRedemptions { get; set; } = new List<LoyaltyRedemption>();

    public virtual ICollection<RewardStockAdjustment> RewardStockAdjustments { get; set; } = new List<RewardStockAdjustment>();

    public virtual LoyaltySystem? System { get; set; }
}
