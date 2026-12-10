using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

using LoyaltySystem.App.Infrastructure.Http;
namespace LoyaltySystem.App.Services;
public sealed class PointRulesApiClient(LoyaltyApiTransport transport)
{

    public async Task<List<AdminRuleDto>> GetRulesAsync(string? systemId = null)
    {
        var request = transport.CreateRequest(HttpMethod.Get, "api/v1/admin/rules", admin: true, systemId: systemId);
        var response = await transport.Http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return [];
        }

        return await response.Content.ReadFromJsonAsync<List<AdminRuleDto>>() ?? [];
    }


    public async Task<AdminRuleDto?> CreateRuleAsync(AdminRuleDto rule)
    {
        var request = transport.CreateRequest(HttpMethod.Post, "api/v1/admin/rules", admin: true, systemId: rule.SystemId);
        request.Content = JsonContent.Create(rule);
        var response = await transport.Http.SendAsync(request);
        await LoyaltyApiTransport.EnsureSuccessAsync(response, "Failed to create rule.");
        return await response.Content.ReadFromJsonAsync<AdminRuleDto>();
    }


    public async Task<bool> UpdateRuleAsync(int ruleId, UpdateRuleDto rule)
    {
        var request = transport.CreateRequest(HttpMethod.Put, $"api/v1/admin/rules/{ruleId}", admin: true, systemId: rule.SystemId);
        request.Content = JsonContent.Create(rule);
        var response = await transport.Http.SendAsync(request);
        await LoyaltyApiTransport.EnsureSuccessAsync(response, "Failed to update rule.");
        return true;
    }


    public async Task<AdminRuleDto?> PublishRuleAsync(int ruleId, string systemId)
    {
        var request = transport.CreateRequest(HttpMethod.Post, $"api/v1/admin/rules/{ruleId}/publish", admin: true, systemId: systemId);
        var response = await transport.Http.SendAsync(request);
        await LoyaltyApiTransport.EnsureSuccessAsync(response, "Failed to publish rule.");
        return await response.Content.ReadFromJsonAsync<AdminRuleDto>();
    }


    public async Task<bool> DeleteRuleAsync(int ruleId, string systemId)
    {
        var request = transport.CreateRequest(HttpMethod.Delete, $"api/v1/admin/rules/{ruleId}", admin: true, systemId: systemId);
        var response = await transport.Http.SendAsync(request);
        await LoyaltyApiTransport.EnsureSuccessAsync(response, "Failed to delete rule.");
        return true;
    }


    public async Task<PagedResult<AdminRuleDto>?> GetRulesPagedAsync(RuleSearchFilterDto filter)
    {
        var query = $"?page={filter.Page}&pageSize={filter.PageSize}";
        if (!string.IsNullOrEmpty(filter.SystemId))
        {
            query += $"&systemId={Uri.EscapeDataString(filter.SystemId)}";
        }

        if (!string.IsNullOrEmpty(filter.EventKey))
        {
            query += $"&eventKey={Uri.EscapeDataString(filter.EventKey)}";
        }

        if (!string.IsNullOrEmpty(filter.Status))
        {
            query += $"&status={Uri.EscapeDataString(filter.Status)}";
        }

        var request = transport.CreateRequest(HttpMethod.Get, $"api/v1/admin/rules/paged{query}", admin: true);
        var response = await transport.Http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<PagedResult<AdminRuleDto>>();
    }

}
