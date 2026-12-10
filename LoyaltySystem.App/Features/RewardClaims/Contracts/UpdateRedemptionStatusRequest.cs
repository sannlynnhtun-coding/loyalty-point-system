using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

namespace LoyaltySystem.App.Services;

public class UpdateRedemptionStatusRequest
{
    public string Status { get; set; } = string.Empty;
    public string? StaffNote { get; set; }
    public string? Reason { get; set; }
}
