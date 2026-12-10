using System.ComponentModel.DataAnnotations;

namespace LoyaltySystem.Api.Features.Admin;

public class DashboardStatsResponse
{
    public int SystemsCount { get; set; }
    public int UserCount { get; set; }
    public int RulesCount { get; set; }
    public int PendingRedemptions { get; set; }
}
