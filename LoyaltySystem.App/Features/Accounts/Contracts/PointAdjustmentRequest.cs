using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

namespace LoyaltySystem.App.Services;

public class PointAdjustmentRequest
{
    public string ExternalUserId { get; set; } = string.Empty;
    public string? SystemId { get; set; }
    public string AdjustmentType { get; set; } = string.Empty;
    public int Points { get; set; }
    public string Reason { get; set; } = string.Empty;
}
