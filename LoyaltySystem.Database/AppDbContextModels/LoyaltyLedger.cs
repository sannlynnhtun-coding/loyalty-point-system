using System;
using System.Collections.Generic;

namespace LoyaltySystem.Database.AppDbContextModels;

public partial class LoyaltyLedger
{
    public long Id { get; set; }

    public Guid? AccountId { get; set; }

    public int PointDelta { get; set; }

    public string EventKey { get; set; } = null!;

    public string? ReferenceId { get; set; }

    public string? Description { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? ExpiryDate { get; set; }

    public int? RemainingPoints { get; set; }

    public bool? IsExpired { get; set; }

    public string? Metadata { get; set; }

    public virtual LoyaltyAccount? Account { get; set; }
}
