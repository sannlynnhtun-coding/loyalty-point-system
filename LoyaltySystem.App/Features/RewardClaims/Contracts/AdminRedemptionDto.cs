using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

namespace LoyaltySystem.App.Services;

public class AdminRedemptionDto
{
    public Guid Id { get; set; }
    public string SystemId { get; set; } = string.Empty;
    public string ExternalUserId { get; set; } = string.Empty;
    public string RewardName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int PointCost { get; set; }
    public DateTime? RedeemedAt { get; set; }
    public string? HandledBy { get; set; }
    public DateTime? HandledAt { get; set; }
    public string? CancelReason { get; set; }
    public string? StaffNote { get; set; }
}
