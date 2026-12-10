using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

namespace LoyaltySystem.App.Services;

public class LoyaltyAccountResponse
{
    public Guid AccountId { get; set; }
    public string ExternalUserId { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public int CurrentBalance { get; set; }
    public int LifetimePoints { get; set; }
    public string Tier { get; set; } = string.Empty;
}
