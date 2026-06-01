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

    public string? HandledBy { get; set; }

    public DateTime? HandledAt { get; set; }

    public string? CancelReason { get; set; }

    public string? StaffNote { get; set; }

    public virtual LoyaltyAccount? Account { get; set; }

    public virtual LoyaltyReward? Reward { get; set; }
}
