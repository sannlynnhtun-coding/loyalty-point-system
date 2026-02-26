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

    public virtual LoyaltyAccount? Account { get; set; }
}
