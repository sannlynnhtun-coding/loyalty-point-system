using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

namespace LoyaltySystem.App.Services;

public class ReconciliationReportDto
{
    public string SystemName { get; set; } = string.Empty;
    public string SystemId { get; set; } = string.Empty;
    public string ExternalUserId { get; set; } = string.Empty;
    public int StoredBalance { get; set; }
    public int LedgerBalance { get; set; }
    public int Difference { get; set; }
    public string Status { get; set; } = string.Empty;
}
