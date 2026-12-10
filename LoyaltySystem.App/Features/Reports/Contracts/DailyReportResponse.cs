using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

namespace LoyaltySystem.App.Services;

public class DailyReportResponse
{
    public DateTime Date { get; set; }
    public string? SystemId { get; set; }
    public int IssuedPoints { get; set; }
    public int RedeemedPoints { get; set; }
    public int PendingClaims { get; set; }
    public int LowStockRewards { get; set; }
}
