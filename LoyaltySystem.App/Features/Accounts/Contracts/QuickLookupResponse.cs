using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

namespace LoyaltySystem.App.Services;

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
    public List<AdminLedgerEntryDto> RecentPointHistory { get; set; } = [];
    public List<QuickLookupRewardDto> AvailableRewards { get; set; } = [];
    public List<AdminRedemptionDto> RecentClaims { get; set; } = [];
}
