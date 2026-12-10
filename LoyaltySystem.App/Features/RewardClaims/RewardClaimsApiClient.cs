using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

using LoyaltySystem.App.Infrastructure.Http;
namespace LoyaltySystem.App.Services;
public sealed class RewardClaimsApiClient(LoyaltyApiTransport transport)
{

    public async Task<PagedResult<AdminRedemptionDto>?> GetPendingRedemptionsAsync(PendingRedemptionSearchFilterDto filter)
    {
        var query = $"?page={filter.Page}&pageSize={filter.PageSize}";
        var request = transport.CreateRequest(HttpMethod.Get, $"api/v1/admin/redemptions/pending{query}", admin: true, systemId: filter.SystemId);
        var response = await transport.Http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<PagedResult<AdminRedemptionDto>>();
    }


    public async Task UpdateRedemptionStatusAsync(Guid id, string systemId, string newStatus, string? staffNote = null, string? reason = null)
    {
        var request = transport.CreateRequest(HttpMethod.Put, $"api/v1/admin/redemptions/{id}/status", admin: true, systemId: systemId);
        request.Content = JsonContent.Create(new UpdateRedemptionStatusRequest
        {
            Status = newStatus,
            StaffNote = staffNote,
            Reason = reason
        });

        var response = await transport.Http.SendAsync(request);
        await LoyaltyApiTransport.EnsureSuccessAsync(response, "Failed to update reward claim.");
    }


    public async Task<PagedResult<AdminRedemptionDto>?> GetRedemptionHistoryAsync(RedemptionSearchFilterDto filter)
    {
        var query = $"?page={filter.Page}&pageSize={filter.PageSize}";
        if (!string.IsNullOrEmpty(filter.SystemId))
        {
            query += $"&systemId={Uri.EscapeDataString(filter.SystemId)}";
        }

        if (!string.IsNullOrEmpty(filter.SearchTerm))
        {
            query += $"&searchTerm={Uri.EscapeDataString(filter.SearchTerm)}";
        }

        if (!string.IsNullOrEmpty(filter.Status))
        {
            query += $"&status={Uri.EscapeDataString(filter.Status)}";
        }

        var request = transport.CreateRequest(HttpMethod.Get, $"api/v1/admin/redemptions/history{query}", admin: true);
        var response = await transport.Http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<PagedResult<AdminRedemptionDto>>();
    }

}
