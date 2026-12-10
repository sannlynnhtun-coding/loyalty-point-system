using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

using LoyaltySystem.App.Infrastructure.Http;
namespace LoyaltySystem.App.Services;
public sealed class DashboardApiClient(LoyaltyApiTransport transport)
{

    public async Task<DashboardStatsResponse?> GetDashboardStatsAsync(string? systemId = null)
    {
        var request = transport.CreateRequest(HttpMethod.Get, "api/v1/admin/stats", admin: true, systemId: systemId);
        var response = await transport.Http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<DashboardStatsResponse>();
    }


    public async Task<DashboardInsightsResponse?> GetDashboardInsightsAsync(int days, string? systemId = null)
    {
        var request = transport.CreateRequest(HttpMethod.Get, $"api/v1/admin/dashboard/insights?days={days}", admin: true, systemId: systemId);
        var response = await transport.Http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<DashboardInsightsResponse>();
    }

}
