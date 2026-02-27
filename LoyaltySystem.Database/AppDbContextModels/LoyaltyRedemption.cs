using System;
using System.Collections.Generic;

namespace LoyaltySystem.Database.AppDbContextModels;

public partial class LoyaltyRedemption
{
    public Guid Id { get; set; }

    public Guid? AccountId { get; set; }

    public Guid? RewardId { get; set; }

    public string? Status { get; set; }

    public DateTime? RedeemedAt { get; set; }

    public string? Notes { get; set; }

    public virtual LoyaltyAccount? Account { get; set; }

    public virtual LoyaltyReward? Reward { get; set; }
}
