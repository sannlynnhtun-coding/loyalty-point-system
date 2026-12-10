using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

using LoyaltySystem.App.Infrastructure.Http;
namespace LoyaltySystem.App.Services;
public sealed class ReportsApiClient(LoyaltyApiTransport transport)
{

    public async Task<DailyReportResponse?> GetDailyReportAsync(DateTime? date = null)
    {
        var query = date.HasValue ? $"?date={Uri.EscapeDataString(date.Value.ToString("yyyy-MM-dd"))}" : string.Empty;
        var request = transport.CreateRequest(HttpMethod.Get, $"api/v1/admin/reports/daily{query}", admin: true);
        var response = await transport.Http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<DailyReportResponse>();
    }

}
