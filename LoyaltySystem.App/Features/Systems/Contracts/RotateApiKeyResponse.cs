using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

namespace LoyaltySystem.App.Services;

public class RotateApiKeyResponse
{
    public string SystemId { get; set; } = string.Empty;
    public Guid? ApiKey { get; set; }
    public DateTime? LastRotated { get; set; }
}
