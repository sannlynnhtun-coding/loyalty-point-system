using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

using LoyaltySystem.App.Infrastructure.Http;
namespace LoyaltySystem.App.Services;
public sealed class SystemsApiClient(LoyaltyApiTransport transport)
{

    public async Task<RotateApiKeyResponse?> RotateSystemApiKeyAsync(string systemId)
    {
        var request = transport.CreateRequest(HttpMethod.Post, $"api/v1/admin/systems/{Uri.EscapeDataString(systemId)}/rotate-api-key", admin: true);
        var response = await transport.Http.SendAsync(request);
        await LoyaltyApiTransport.EnsureSuccessAsync(response, "Failed to rotate API key.");
        return await response.Content.ReadFromJsonAsync<RotateApiKeyResponse>();
    }


    // --- SYSTEMS ---
    public async Task<List<SystemDto>> GetSystemsAsync()
    {
        var request = transport.CreateRequest(HttpMethod.Get, "api/v1/systems", admin: true);
        var response = await transport.Http.SendAsync(request);
        await LoyaltyApiTransport.EnsureSuccessAsync(response, "Failed to load systems.");
        return await response.Content.ReadFromJsonAsync<List<SystemDto>>() ?? [];
    }


    public async Task<SystemDto?> CreateSystemAsync(CreateSystemRequest request)
    {
        var message = transport.CreateRequest(HttpMethod.Post, "api/v1/systems", admin: true);
        message.Content = JsonContent.Create(request);
        var response = await transport.Http.SendAsync(message);
        if (response.IsSuccessStatusCode)
        {
            return await response.Content.ReadFromJsonAsync<SystemDto>();
        }

        return null;
    }


    public async Task<bool> DeleteSystemAsync(string systemId)
    {
        var request = transport.CreateRequest(HttpMethod.Delete, $"api/v1/systems/{Uri.EscapeDataString(systemId)}", admin: true);
        var response = await transport.Http.SendAsync(request);
        return response.IsSuccessStatusCode;
    }


    public async Task<PagedResult<SystemDto>?> GetSystemsPagedAsync(SystemSearchFilterDto filter)
    {
        var query = $"?page={filter.Page}&pageSize={filter.PageSize}";
        if (!string.IsNullOrEmpty(filter.SearchTerm))
        {
            query += $"&searchTerm={Uri.EscapeDataString(filter.SearchTerm)}";
        }

        var request = transport.CreateRequest(HttpMethod.Get, $"api/v1/systems/paged{query}", admin: true);
        var response = await transport.Http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<PagedResult<SystemDto>>();
    }


    public async Task<bool> UpdateSystemAsync(string systemId, UpdateSystemRequest request)
    {
        var message = transport.CreateRequest(HttpMethod.Put, $"api/v1/systems/{Uri.EscapeDataString(systemId)}", admin: true);
        message.Content = JsonContent.Create(request);
        var response = await transport.Http.SendAsync(message);
        return response.IsSuccessStatusCode;
    }

}
