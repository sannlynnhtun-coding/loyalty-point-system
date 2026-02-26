using System.Net.Http.Json;

namespace LoyaltySystem.App.Services;

public class LoyaltyApiClient
{
    private readonly HttpClient _http;

    public LoyaltyApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<DashboardStatsResponse?> GetDashboardStatsAsync()
    {
        return await _http.GetFromJsonAsync<DashboardStatsResponse>("api/v1/admin/stats");
    }

    public async Task<List<AdminRuleDto>> GetRulesAsync()
    {
        return await _http.GetFromJsonAsync<List<AdminRuleDto>>("api/v1/admin/rules") ?? new List<AdminRuleDto>();
    }

    public async Task<AdminRuleDto?> CreateRuleAsync(AdminRuleDto rule)
    {
        var response = await _http.PostAsJsonAsync("api/v1/admin/rules", rule);
        if (response.IsSuccessStatusCode)
        {
            return await response.Content.ReadFromJsonAsync<AdminRuleDto>();
        }
        return null;
    }

    public async Task<List<AdminRedemptionDto>> GetPendingRedemptionsAsync()
    {
        return await _http.GetFromJsonAsync<List<AdminRedemptionDto>>("api/v1/admin/redemptions/pending") ?? new List<AdminRedemptionDto>();
    }

    public async Task UpdateRedemptionStatusAsync(Guid id, string newStatus)
    {
        await _http.PutAsJsonAsync($"api/v1/admin/redemptions/{id}/status", new { Status = newStatus });
    }

    public async Task<List<AdminLedgerEntryDto>> SearchLedgerAsync(string userId)
    {
        return await _http.GetFromJsonAsync<List<AdminLedgerEntryDto>>($"api/v1/admin/ledger/search?userId={userId}") ?? new List<AdminLedgerEntryDto>();
    }

    // --- SYSTEMS ---
    public async Task<List<SystemDto>> GetSystemsAsync()
    {
        return await _http.GetFromJsonAsync<List<SystemDto>>("api/v1/systems") ?? new List<SystemDto>();
    }

    public async Task<SystemDto?> CreateSystemAsync(CreateSystemRequest request)
    {
        var response = await _http.PostAsJsonAsync("api/v1/systems", request);
        if (response.IsSuccessStatusCode)
        {
            return await response.Content.ReadFromJsonAsync<SystemDto>();
        }
        return null;
    }

    // --- ACCOUNTS ---
    public async Task<LoyaltyAccountResponse?> GetAccountAsync(string systemId, string userId)
    {
        var response = await _http.GetAsync($"api/v1/accounts/{systemId}/{userId}");
        if (response.IsSuccessStatusCode)
        {
            return await response.Content.ReadFromJsonAsync<LoyaltyAccountResponse>();
        }
        return null; // Return null if not found
    }

    // --- REWARDS ---
    public async Task<List<RewardDto>> GetActiveRewardsAsync(string systemId)
    {
        return await _http.GetFromJsonAsync<List<RewardDto>>($"api/v1/rewards/{systemId}") ?? new List<RewardDto>();
    }

    // --- CONSUMER ACTIONS (Events & Redemptions) ---
    public async Task<int?> ProcessEventAsync(string systemId, EventProcessRequest request)
    {
        var requestMessage = new HttpRequestMessage(HttpMethod.Post, "api/v1/events/process");
        requestMessage.Headers.Add("x-system-id", systemId);
        requestMessage.Content = JsonContent.Create(request);

        var response = await _http.SendAsync(requestMessage);
        if (response.IsSuccessStatusCode)
        {
            var result = await response.Content.ReadFromJsonAsync<ProcessEventResponse>();
            return result?.CurrentBalance;
        }
        return null;
    }

    public async Task<bool> ClaimRewardAsync(string systemId, RedemptionClaimRequest request)
    {
        var requestMessage = new HttpRequestMessage(HttpMethod.Post, "api/v1/redemption/claim");
        requestMessage.Headers.Add("x-system-id", systemId);
        requestMessage.Content = JsonContent.Create(request);

        var response = await _http.SendAsync(requestMessage);
        if (response.IsSuccessStatusCode)
        {
            var result = await response.Content.ReadFromJsonAsync<ClaimRewardResponse>();
            return result?.Success ?? false;
        }
        return false;
    }
}

// Mirroring the API DTOs
public class DashboardStatsResponse
{
    public int SystemsCount { get; set; }
    public int RulesCount { get; set; }
    public int PendingRedemptions { get; set; }
}

public class AdminRuleDto
{
    public int Id { get; set; }
    public string SystemId { get; set; } = string.Empty;
    public string EventKey { get; set; } = string.Empty;
    public string CalculationType { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public bool IsActive { get; set; }
}

public class AdminRedemptionDto
{
    public Guid Id { get; set; }
    public string SystemId { get; set; } = string.Empty;
    public string ExternalUserId { get; set; } = string.Empty;
    public string RewardName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? RedeemedAt { get; set; }
}

public class AdminLedgerEntryDto
{
    public long Id { get; set; }
    public string SystemId { get; set; } = string.Empty;
    public int PointDelta { get; set; }
    public string EventKey { get; set; } = string.Empty;
    public string ReferenceId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime? CreatedAt { get; set; }
}

public class SystemDto
{
    public string SystemId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public Guid? ApiKey { get; set; }
    public DateTime? CreatedAt { get; set; }
}

public class CreateSystemRequest
{
    public string SystemId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
}

public class LoyaltyAccountResponse
{
    public Guid AccountId { get; set; }
    public string ExternalUserId { get; set; } = string.Empty;
    public int CurrentBalance { get; set; }
    public int LifetimePoints { get; set; }
    public string Tier { get; set; } = string.Empty;
}

public class RewardDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int PointCost { get; set; }
    public int StockQuantity { get; set; }
}

public class EventProcessRequest
{
    public string ExternalUserId { get; set; } = string.Empty;
    public string EventKey { get; set; } = string.Empty;
    public decimal EventValue { get; set; }
    public string ReferenceId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class RedemptionClaimRequest
{
    public string ExternalUserId { get; set; } = string.Empty;
    public Guid RewardId { get; set; }
}

// Wrapper responses for simple anonymous types returned by endpoints
public class ProcessEventResponse
{
    public int CurrentBalance { get; set; }
}

public class ClaimRewardResponse
{
    public bool Success { get; set; }
}
