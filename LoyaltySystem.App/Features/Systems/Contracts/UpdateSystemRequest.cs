using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

namespace LoyaltySystem.App.Services;

public class UpdateSystemRequest
{
    public string DisplayName { get; set; } = string.Empty;
    public string? Password { get; set; }
}
