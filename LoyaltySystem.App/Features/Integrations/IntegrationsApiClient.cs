using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

using LoyaltySystem.App.Infrastructure.Http;
namespace LoyaltySystem.App.Services;
public sealed class IntegrationsApiClient(LoyaltyApiTransport transport)
{

    // --- CONSUMER ACTIONS (Events & Redemptions) ---
    public async Task<int?> ProcessEventAsync(string systemId, string apiKey, EventProcessRequest requestDto)
    {
        var request = transport.CreateRequest(HttpMethod.Post, "api/v1/events/process", systemId: systemId, apiKey: apiKey);
        request.Content = JsonContent.Create(requestDto);

        var response = await transport.Http.SendAsync(request);
        if (response.IsSuccessStatusCode)
        {
            var result = await response.Content.ReadFromJsonAsync<ProcessEventResponse>();
            return result?.CurrentBalance;
        }

        var errorContent = await response.Content.ReadAsStringAsync();
        throw new Exception(errorContent);
    }


    public async Task<bool> ClaimRewardAsync(string systemId, string apiKey, RedemptionClaimRequest requestDto)
    {
        var request = transport.CreateRequest(HttpMethod.Post, "api/v1/redemption/claim", systemId: systemId, apiKey: apiKey);
        request.Content = JsonContent.Create(requestDto);

        var response = await transport.Http.SendAsync(request);
        if (response.IsSuccessStatusCode)
        {
            var result = await response.Content.ReadFromJsonAsync<ClaimRewardResponse>();
            return result?.Success ?? false;
        }

        var errorContent = await response.Content.ReadAsStringAsync();
        throw new Exception(errorContent);
    }

}
