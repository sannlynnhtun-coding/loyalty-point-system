using System;
using System.Collections.Generic;

namespace LoyaltySystem.Database.AppDbContextModels;

public partial class LoyaltySystem
{
    public string SystemId { get; set; } = null!;

    public string DisplayName { get; set; } = null!;

    public Guid? ApiKey { get; set; }

    public DateTime? CreatedAt { get; set; }
    public string? Password { get; set; }

    public DateTime? LastApiKeyRotatedAt { get; set; }


    public virtual ICollection<LoyaltyAccount> LoyaltyAccounts { get; set; } = new List<LoyaltyAccount>();

    public virtual ICollection<LoyaltyReward> LoyaltyRewards { get; set; } = new List<LoyaltyReward>();

    public virtual ICollection<LoyaltyRule> LoyaltyRules { get; set; } = new List<LoyaltyRule>();
}
