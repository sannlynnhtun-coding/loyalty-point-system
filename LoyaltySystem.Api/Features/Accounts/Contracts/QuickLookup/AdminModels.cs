using System.ComponentModel.DataAnnotations;

namespace LoyaltySystem.Api.Features.Admin;

public class QuickLookupQuery
{
    public string? ExternalUserId { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
}

public class QuickLookupResponse
{
    public Guid AccountId { get; set; }
    public string ExternalUserId { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public string? SystemId { get; set; }
    public int CurrentBalance { get; set; }
    public int LifetimePoints { get; set; }
    public string? Tier { get; set; }
    public List<AdminLedgerEntryDto> RecentPointHistory { get; set; } = new();
    public List<QuickLookupRewardDto> AvailableRewards { get; set; } = new();
    public List<AdminRedemptionDto> RecentClaims { get; set; } = new();
}

public class QuickLookupRewardDto
{
    public Guid RewardId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int PointCost { get; set; }
    public int StockQuantity { get; set; }
}
