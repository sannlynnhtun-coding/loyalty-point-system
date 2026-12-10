using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

namespace LoyaltySystem.App.Services;

public class RewardStockAdjustmentResponse
{
    public Guid RewardId { get; set; }
    public int PreviousStock { get; set; }
    public int NewStock { get; set; }
}
