using System;
using System.Collections.Generic;

namespace LoyaltySystem.Database.AppDbContextModels;

public partial class LoyaltyAccount
{
    public Guid Id { get; set; }

    public string? SystemId { get; set; }

    public string ExternalUserId { get; set; } = null!;

    public string? FullName { get; set; }

    public int? CurrentBalance { get; set; }

    public int? LifetimePoints { get; set; }

    public string? Tier { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? Mobile { get; set; }

    public string? Email { get; set; }

    public virtual ICollection<LoyaltyLedger> LoyaltyLedgers { get; set; } = new List<LoyaltyLedger>();

    public virtual ICollection<LoyaltyRedemption> LoyaltyRedemptions { get; set; } = new List<LoyaltyRedemption>();

    public virtual LoyaltySystem? System { get; set; }
}
