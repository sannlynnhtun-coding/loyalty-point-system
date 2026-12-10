using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

namespace LoyaltySystem.App.Services;

public class QuickLookupQuery
{
    public string? ExternalUserId { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
}
