using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

namespace LoyaltySystem.App.Services;

public class UpdateAccountDto
{
    public string? FullName { get; set; }
    public string? Tier { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
}
