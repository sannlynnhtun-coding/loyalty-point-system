using System;
using System.Collections.Generic;

namespace LoyaltySystem.Database.AppDbContextModels;

public partial class LoyaltyRule
{
    public int Id { get; set; }

    public string? SystemId { get; set; }

    public string EventKey { get; set; } = null!;

    public string CalculationType { get; set; } = null!;

    public decimal Value { get; set; }

    public bool? IsActive { get; set; }

    public string? Description { get; set; }

    public string? Status { get; set; }

    public DateTime? PublishedAt { get; set; }

    public virtual LoyaltySystem? System { get; set; }
}
