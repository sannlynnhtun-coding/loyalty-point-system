using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

namespace LoyaltySystem.App.Services;

public class LedgerSearchFilterDto
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? SystemId { get; set; }
    public string UserId { get; set; } = string.Empty;
}
