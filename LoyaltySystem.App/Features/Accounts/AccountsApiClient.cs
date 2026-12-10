using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

using LoyaltySystem.App.Infrastructure.Http;
namespace LoyaltySystem.App.Services;
public sealed class AccountsApiClient(LoyaltyApiTransport transport)
{

    public async Task<QuickLookupResponse?> QuickLookupAsync(QuickLookupQuery query, string? systemId = null)
    {
        var queryParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(query.ExternalUserId))
        {
            queryParts.Add($"externalUserId={Uri.EscapeDataString(query.ExternalUserId)}");
        }

        if (!string.IsNullOrWhiteSpace(query.Mobile))
        {
            queryParts.Add($"mobile={Uri.EscapeDataString(query.Mobile)}");
        }

        if (!string.IsNullOrWhiteSpace(query.Email))
        {
            queryParts.Add($"email={Uri.EscapeDataString(query.Email)}");
        }

        var qs = queryParts.Count == 0 ? string.Empty : $"?{string.Join("&", queryParts)}";
        var request = transport.CreateRequest(HttpMethod.Get, $"api/v1/admin/customers/quick-lookup{qs}", admin: true, systemId: systemId);
        var response = await transport.Http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<QuickLookupResponse>();
    }


    public async Task<PointAdjustmentResponse?> AdjustPointsAsync(PointAdjustmentRequest requestDto)
    {
        var request = transport.CreateRequest(HttpMethod.Post, "api/v1/admin/points/adjust", admin: true);
        request.Content = JsonContent.Create(requestDto);
        var response = await transport.Http.SendAsync(request);
        await LoyaltyApiTransport.EnsureSuccessAsync(response, "Failed to adjust points.");
        return await response.Content.ReadFromJsonAsync<PointAdjustmentResponse>();
    }


    // --- ACCOUNTS ---
    public async Task<LoyaltyAccountResponse?> GetAccountAsync(string systemId, string apiKey, string userId)
    {
        var request = transport.CreateRequest(HttpMethod.Get, $"api/v1/accounts/lookup/{Uri.EscapeDataString(userId)}", systemId: systemId, apiKey: apiKey);
        var response = await transport.Http.SendAsync(request);
        if (response.IsSuccessStatusCode)
        {
            return await response.Content.ReadFromJsonAsync<LoyaltyAccountResponse>();
        }

        return null;
    }


    public async Task<PagedResult<AccountDto>?> GetAccountsAsync(AccountSearchFilterDto filter)
    {
        var query = $"?page={filter.Page}&pageSize={filter.PageSize}";
        if (!string.IsNullOrEmpty(filter.SystemId))
        {
            query += $"&systemId={Uri.EscapeDataString(filter.SystemId)}";
        }

        if (!string.IsNullOrEmpty(filter.Tier))
        {
            query += $"&tier={Uri.EscapeDataString(filter.Tier)}";
        }

        if (!string.IsNullOrEmpty(filter.SearchTerm))
        {
            query += $"&searchTerm={Uri.EscapeDataString(filter.SearchTerm)}";
        }

        var request = transport.CreateRequest(HttpMethod.Get, $"api/v1/accounts{query}", admin: true, systemId: filter.SystemId);
        var response = await transport.Http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<PagedResult<AccountDto>>();
    }


    public async Task<AccountDto?> GetAccountByIdAsync(Guid id, string systemId)
    {
        var request = transport.CreateRequest(HttpMethod.Get, $"api/v1/accounts/{id}", admin: true, systemId: systemId);
        var response = await transport.Http.SendAsync(request);
        if (response.IsSuccessStatusCode)
        {
            return await response.Content.ReadFromJsonAsync<AccountDto>();
        }

        return null;
    }


    public async Task<List<AccountHistoryDto>> GetAccountHistoryAsync(Guid accountId, string systemId)
    {
        var request = transport.CreateRequest(HttpMethod.Get, $"api/v1/accounts/{accountId}/history", admin: true, systemId: systemId);
        var response = await transport.Http.SendAsync(request);
        await LoyaltyApiTransport.EnsureSuccessAsync(response, "Failed to load point history.");
        return await response.Content.ReadFromJsonAsync<List<AccountHistoryDto>>() ?? [];
    }


    public async Task<AccountDto?> CreateAccountAsync(CreateAccountDto requestDto)
    {
        var request = transport.CreateRequest(HttpMethod.Post, "api/v1/accounts", systemId: requestDto.SystemId);
        request.Content = JsonContent.Create(requestDto);

        var response = await transport.Http.SendAsync(request);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<AccountDto>() : null;
    }


    public async Task<bool> UpdateAccountAsync(Guid id, string systemId, UpdateAccountDto request)
    {
        var message = transport.CreateRequest(HttpMethod.Put, $"api/v1/accounts/{id}", admin: true, systemId: systemId);
        message.Content = JsonContent.Create(request);
        var response = await transport.Http.SendAsync(message);
        return response.IsSuccessStatusCode;
    }


    public async Task<bool> DeleteAccountAsync(Guid id, string systemId)
    {
        var request = transport.CreateRequest(HttpMethod.Delete, $"api/v1/accounts/{id}", admin: true, systemId: systemId);
        var response = await transport.Http.SendAsync(request);
        return response.IsSuccessStatusCode;
    }

}
