using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

namespace LoyaltySystem.App.Services;

public class DashboardInsightsResponse
{
    public int IssuedPoints { get; set; }
    public int RedeemedPoints { get; set; }
    public int NetPointsMovement { get; set; }
    public double AveragePendingAgeHours { get; set; }
    public double OldestPendingAgeHours { get; set; }
    public List<DashboardTrendPointDto> DailyPointMovement { get; set; } = [];
    public List<DashboardTopItemDto> TopEventKeys { get; set; } = [];
    public List<DashboardTopItemDto> TopRewards { get; set; } = [];
}
