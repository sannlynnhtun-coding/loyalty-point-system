using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

namespace LoyaltySystem.App.Services;

public class RewardStockAdjustmentRequest
{
    public int Quantity { get; set; }
    public string Reason { get; set; } = string.Empty;
}
