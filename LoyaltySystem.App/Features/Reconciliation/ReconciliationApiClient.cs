using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

using LoyaltySystem.App.Infrastructure.Http;
namespace LoyaltySystem.App.Services;
public sealed class ReconciliationApiClient(LoyaltyApiTransport transport)
{

    public async Task<List<ReconciliationReportDto>> RunReconciliationAsync(string? systemId = null, bool autoRepair = false)
    {
        var query = $"?autoRepair={autoRepair}";
        if (!string.IsNullOrEmpty(systemId))
        {
            query += $"&systemId={Uri.EscapeDataString(systemId)}";
        }

        var request = transport.CreateRequest(HttpMethod.Post, $"api/v1/admin/reconcile{query}", admin: true);
        var response = await transport.Http.SendAsync(request);
        await LoyaltyApiTransport.EnsureSuccessAsync(response, "Failed to run reconciliation.");
        return await response.Content.ReadFromJsonAsync<List<ReconciliationReportDto>>() ?? [];
    }


    public async Task<List<ReconciliationReportDto>> CheckBalancesAsync(string? systemId = null)
    {
        var query = string.IsNullOrWhiteSpace(systemId) ? string.Empty : $"?systemId={Uri.EscapeDataString(systemId)}";
        var request = transport.CreateRequest(HttpMethod.Post, $"api/v1/admin/reconcile/check{query}", admin: true);
        var response = await transport.Http.SendAsync(request);
        await LoyaltyApiTransport.EnsureSuccessAsync(response, "Failed to check balances.");
        return await response.Content.ReadFromJsonAsync<List<ReconciliationReportDto>>() ?? [];
    }


    public async Task<List<ReconciliationReportDto>> RepairBalancesAsync(string? systemId = null)
    {
        var query = string.IsNullOrWhiteSpace(systemId) ? string.Empty : $"?systemId={Uri.EscapeDataString(systemId)}";
        var request = transport.CreateRequest(HttpMethod.Post, $"api/v1/admin/reconcile/repair{query}", admin: true);
        var response = await transport.Http.SendAsync(request);
        await LoyaltyApiTransport.EnsureSuccessAsync(response, "Failed to repair balances.");
        return await response.Content.ReadFromJsonAsync<List<ReconciliationReportDto>>() ?? [];
    }

}
