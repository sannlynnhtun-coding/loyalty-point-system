using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

using LoyaltySystem.App.Infrastructure.Http;
namespace LoyaltySystem.App.Services;
public sealed class RewardsApiClient(LoyaltyApiTransport transport)
{

    public async Task<RewardStockAdjustmentResponse?> AdjustRewardStockAsync(Guid rewardId, RewardStockAdjustmentRequest requestDto)
    {
        var request = transport.CreateRequest(HttpMethod.Post, $"api/v1/admin/rewards/{rewardId}/stock-adjustments", admin: true);
        request.Content = JsonContent.Create(requestDto);
        var response = await transport.Http.SendAsync(request);
        await LoyaltyApiTransport.EnsureSuccessAsync(response, "Failed to restock reward.");
        return await response.Content.ReadFromJsonAsync<RewardStockAdjustmentResponse>();
    }


    // --- REWARDS ---
    public async Task<List<RewardDto>> GetActiveRewardsAsync(string systemId, string apiKey)
    {
        var request = transport.CreateRequest(HttpMethod.Get, "api/v1/rewards/active", systemId: systemId, apiKey: apiKey);
        var response = await transport.Http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return [];
        }

        return await response.Content.ReadFromJsonAsync<List<RewardDto>>() ?? [];
    }


    public async Task<PagedResult<RewardDto>?> GetRewardsAsync(RewardSearchFilterDto filter)
    {
        var query = $"?page={filter.Page}&pageSize={filter.PageSize}";
        if (!string.IsNullOrEmpty(filter.SystemId))
        {
            query += $"&systemId={Uri.EscapeDataString(filter.SystemId)}";
        }

        if (filter.IsActive.HasValue)
        {
            query += $"&isActive={filter.IsActive.Value}";
        }

        if (!string.IsNullOrEmpty(filter.SearchTerm))
        {
            query += $"&searchTerm={Uri.EscapeDataString(filter.SearchTerm)}";
        }

        if (!string.IsNullOrEmpty(filter.StockFilter))
        {
            query += $"&stockFilter={Uri.EscapeDataString(filter.StockFilter)}";
        }

        var request = transport.CreateRequest(HttpMethod.Get, $"api/v1/rewards{query}", admin: true, systemId: filter.SystemId);
        var response = await transport.Http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<PagedResult<RewardDto>>();
    }


    public async Task<RewardDto?> CreateRewardAsync(string systemId, CreateRewardDto requestDto)
    {
        var request = transport.CreateRequest(HttpMethod.Post, "api/v1/rewards", systemId: systemId);
        request.Content = JsonContent.Create(requestDto);

        var response = await transport.Http.SendAsync(request);
        await LoyaltyApiTransport.EnsureSuccessAsync(response, "Failed to create reward.");
        return await response.Content.ReadFromJsonAsync<RewardDto>();
    }


    public async Task<bool> UpdateRewardAsync(Guid id, string systemId, UpdateRewardDto request)
    {
        var message = transport.CreateRequest(HttpMethod.Put, $"api/v1/rewards/{id}", admin: true, systemId: systemId);
        message.Content = JsonContent.Create(request);
        var response = await transport.Http.SendAsync(message);
        await LoyaltyApiTransport.EnsureSuccessAsync(response, "Failed to update reward.");
        return true;
    }


    public async Task<bool> DeleteRewardAsync(Guid id, string systemId)
    {
        var request = transport.CreateRequest(HttpMethod.Delete, $"api/v1/rewards/{id}", admin: true, systemId: systemId);
        var response = await transport.Http.SendAsync(request);
        await LoyaltyApiTransport.EnsureSuccessAsync(response, "Failed to delete reward.");
        return true;
    }

}
