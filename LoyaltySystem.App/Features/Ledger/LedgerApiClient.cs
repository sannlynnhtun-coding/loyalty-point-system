using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

using LoyaltySystem.App.Infrastructure.Http;
namespace LoyaltySystem.App.Services;
public sealed class LedgerApiClient(LoyaltyApiTransport transport)
{

    public async Task<PagedResult<AdminLedgerEntryDto>?> SearchLedgerPagedAsync(LedgerSearchFilterDto filter)
    {
        var query = $"?userId={Uri.EscapeDataString(filter.UserId)}&page={filter.Page}&pageSize={filter.PageSize}";
        if (!string.IsNullOrEmpty(filter.SystemId))
        {
            query += $"&systemId={Uri.EscapeDataString(filter.SystemId)}";
        }

        var request = transport.CreateRequest(HttpMethod.Get, $"api/v1/admin/ledger/search-paged{query}", admin: true);
        var response = await transport.Http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<PagedResult<AdminLedgerEntryDto>>();
    }


    public async Task<List<AdminLedgerEntryDto>> SearchLedgerAsync(string userId, string? systemId = null)
    {
        var query = $"userId={Uri.EscapeDataString(userId)}";
        if (!string.IsNullOrEmpty(systemId))
        {
            query += $"&systemId={Uri.EscapeDataString(systemId)}";
        }

        var request = transport.CreateRequest(HttpMethod.Get, $"api/v1/admin/ledger/search?{query}", admin: true);
        var response = await transport.Http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return [];
        }

        return await response.Content.ReadFromJsonAsync<List<AdminLedgerEntryDto>>() ?? [];
    }

}
