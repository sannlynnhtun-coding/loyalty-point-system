using System.ComponentModel.DataAnnotations;

namespace LoyaltySystem.Api.Features.Admin;

public class DashboardInsightsResponse
{
    public int IssuedPoints { get; set; }
    public int RedeemedPoints { get; set; }
    public int NetPointsMovement { get; set; }
    public double AveragePendingAgeHours { get; set; }
    public double OldestPendingAgeHours { get; set; }
    public List<DashboardTrendPointDto> DailyPointMovement { get; set; } = new();
    public List<DashboardTopItemDto> TopEventKeys { get; set; } = new();
    public List<DashboardTopItemDto> TopRewards { get; set; } = new();
}

public class DashboardTrendPointDto
{
    public DateTime Date { get; set; }
    public int IssuedPoints { get; set; }
    public int RedeemedPoints { get; set; }
}

public class DashboardTopItemDto
{
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
}
