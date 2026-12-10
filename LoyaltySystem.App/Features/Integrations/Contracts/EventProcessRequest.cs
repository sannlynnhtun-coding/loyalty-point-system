using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

namespace LoyaltySystem.App.Services;

public class EventProcessRequest
{
    public string ExternalUserId { get; set; } = string.Empty;
    public string EventKey { get; set; } = string.Empty;
    public decimal EventValue { get; set; }
    public string ReferenceId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public object? Metadata { get; set; }
}
