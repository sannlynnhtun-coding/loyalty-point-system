using System.Net.Http.Json;

namespace LoyaltySystem.App.Services;

public class LoyaltyApiClient
{
    private readonly HttpClient _http;

    public LoyaltyApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<DashboardStatsResponse?> GetDashboardStatsAsync(string? systemId = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "api/v1/admin/stats");
        if (!string.IsNullOrEmpty(systemId))
        {
            request.Headers.Add("x-system-id", systemId);
        }

        var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<DashboardStatsResponse>();
    }

    public async Task<DashboardInsightsResponse?> GetDashboardInsightsAsync(int days, string? systemId = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"api/v1/admin/dashboard/insights?days={days}");
        if (!string.IsNullOrEmpty(systemId))
        {
            request.Headers.Add("x-system-id", systemId);
        }

        var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<DashboardInsightsResponse>();
    }

    public async Task<List<AdminRuleDto>> GetRulesAsync(string? systemId = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "api/v1/admin/rules");
        if (!string.IsNullOrEmpty(systemId)) request.Headers.Add("x-system-id", systemId);
        
        var response = await _http.SendAsync(request);
        if (response.IsSuccessStatusCode)
        {
            return await response.Content.ReadFromJsonAsync<List<AdminRuleDto>>() ?? new List<AdminRuleDto>();
        }
        return new List<AdminRuleDto>();
    }

    public async Task<AdminRuleDto?> CreateRuleAsync(AdminRuleDto rule)
    {
        var response = await _http.PostAsJsonAsync("api/v1/admin/rules", rule);
        await EnsureSuccessAsync(response, "Failed to create rule.");
        return await response.Content.ReadFromJsonAsync<AdminRuleDto>();
    }

    public async Task<bool> UpdateRuleAsync(int ruleId, UpdateRuleDto rule)
    {
        var response = await _http.PutAsJsonAsync($"api/v1/admin/rules/{ruleId}", rule);
        await EnsureSuccessAsync(response, "Failed to update rule.");
        return true;
    }

    public async Task<bool> DeleteRuleAsync(int ruleId)
    {
        var response = await _http.DeleteAsync($"api/v1/admin/rules/{ruleId}");
        await EnsureSuccessAsync(response, "Failed to delete rule.");
        return true;
    }

    public async Task<PagedResult<AdminRuleDto>?> GetRulesPagedAsync(RuleSearchFilterDto filter)
    {
        var query = $"?page={filter.Page}&pageSize={filter.PageSize}";
        if (!string.IsNullOrEmpty(filter.SystemId)) query += $"&systemId={Uri.EscapeDataString(filter.SystemId)}";
        if (!string.IsNullOrEmpty(filter.EventKey)) query += $"&eventKey={Uri.EscapeDataString(filter.EventKey)}";

        return await _http.GetFromJsonAsync<PagedResult<AdminRuleDto>>($"api/v1/admin/rules/paged{query}");
    }

    public async Task<PagedResult<AdminRedemptionDto>?> GetPendingRedemptionsAsync(PendingRedemptionSearchFilterDto filter)
    {
        var query = $"?page={filter.Page}&pageSize={filter.PageSize}";
        var request = new HttpRequestMessage(HttpMethod.Get, $"api/v1/admin/redemptions/pending{query}");
        if (!string.IsNullOrEmpty(filter.SystemId))
        {
            request.Headers.Add("x-system-id", filter.SystemId);
        }

        var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<PagedResult<AdminRedemptionDto>>();
    }

    public async Task UpdateRedemptionStatusAsync(Guid id, string newStatus)
    {
        var response = await _http.PutAsJsonAsync($"api/v1/admin/redemptions/{id}/status", new { Status = newStatus });
        await EnsureSuccessAsync(response, "Failed to update reward claim.");
    }

    public async Task<PagedResult<AdminRedemptionDto>?> GetRedemptionHistoryAsync(RedemptionSearchFilterDto filter)
    {
        var query = $"?page={filter.Page}&pageSize={filter.PageSize}";
        if (!string.IsNullOrEmpty(filter.SystemId)) query += $"&systemId={Uri.EscapeDataString(filter.SystemId)}";
        if (!string.IsNullOrEmpty(filter.SearchTerm)) query += $"&searchTerm={Uri.EscapeDataString(filter.SearchTerm)}";
        if (!string.IsNullOrEmpty(filter.Status)) query += $"&status={Uri.EscapeDataString(filter.Status)}";

        return await _http.GetFromJsonAsync<PagedResult<AdminRedemptionDto>>($"api/v1/admin/redemptions/history{query}");
    }

    public async Task<PagedResult<AdminLedgerEntryDto>?> SearchLedgerPagedAsync(LedgerSearchFilterDto filter)
    {
        var query = $"?userId={Uri.EscapeDataString(filter.UserId)}&page={filter.Page}&pageSize={filter.PageSize}";
        if (!string.IsNullOrEmpty(filter.SystemId)) query += $"&systemId={Uri.EscapeDataString(filter.SystemId)}";

        return await _http.GetFromJsonAsync<PagedResult<AdminLedgerEntryDto>>($"api/v1/admin/ledger/search-paged{query}");
    }

    public async Task<List<AdminLedgerEntryDto>> SearchLedgerAsync(string userId, string? systemId = null)
    {
        var query = $"userId={Uri.EscapeDataString(userId)}";
        if (!string.IsNullOrEmpty(systemId)) query += $"&systemId={Uri.EscapeDataString(systemId)}";
        return await _http.GetFromJsonAsync<List<AdminLedgerEntryDto>>($"api/v1/admin/ledger/search?{query}") ?? new List<AdminLedgerEntryDto>();
    }

    public async Task<List<ReconciliationReportDto>> RunReconciliationAsync(string? systemId = null, bool autoRepair = false)
    {
        var query = $"?autoRepair={autoRepair}";
        if (!string.IsNullOrEmpty(systemId)) query += $"&systemId={Uri.EscapeDataString(systemId)}";
        var response = await _http.PostAsync($"api/v1/admin/reconcile{query}", null);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<ReconciliationReportDto>>() ?? new();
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

    public async Task<bool> DeleteSystemAsync(string systemId)
    {
        var response = await _http.DeleteAsync($"api/v1/systems/{Uri.EscapeDataString(systemId)}");
        return response.IsSuccessStatusCode;
    }

    public async Task<PagedResult<SystemDto>?> GetSystemsPagedAsync(SystemSearchFilterDto filter)
    {
        var query = $"?page={filter.Page}&pageSize={filter.PageSize}";
        if (!string.IsNullOrEmpty(filter.SearchTerm)) query += $"&searchTerm={Uri.EscapeDataString(filter.SearchTerm)}";

        return await _http.GetFromJsonAsync<PagedResult<SystemDto>>($"api/v1/systems/paged{query}");
    }

    public async Task<bool> UpdateSystemAsync(string systemId, UpdateSystemRequest request)
    {
        var response = await _http.PutAsJsonAsync($"api/v1/systems/{Uri.EscapeDataString(systemId)}", request);
        return response.IsSuccessStatusCode;
    }

    // --- ACCOUNTS ---
    public async Task<LoyaltyAccountResponse?> GetAccountAsync(string systemId, string userId)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"api/v1/accounts/lookup/{Uri.EscapeDataString(userId)}");
        request.Headers.Add("x-system-id", systemId);

        var response = await _http.SendAsync(request);
        if (response.IsSuccessStatusCode)
        {
            return await response.Content.ReadFromJsonAsync<LoyaltyAccountResponse>();
        }
        return null;
    }

    public async Task<PagedResult<AccountDto>?> GetAccountsAsync(AccountSearchFilterDto filter)
    {
        var query = $"?page={filter.Page}&pageSize={filter.PageSize}";
        if (!string.IsNullOrEmpty(filter.SystemId)) query += $"&systemId={filter.SystemId}";
        if (!string.IsNullOrEmpty(filter.Tier)) query += $"&tier={filter.Tier}";
        if (!string.IsNullOrEmpty(filter.SearchTerm)) query += $"&searchTerm={filter.SearchTerm}";

        return await _http.GetFromJsonAsync<PagedResult<AccountDto>>($"api/v1/accounts{query}");
    }

    public async Task<AccountDto?> GetAccountByIdAsync(Guid id)
    {
        var response = await _http.GetAsync($"api/v1/accounts/{id}");
        if (response.IsSuccessStatusCode)
        {
            return await response.Content.ReadFromJsonAsync<AccountDto>();
        }
        return null;
    }

    public async Task<List<AccountHistoryDto>> GetAccountHistoryAsync(Guid accountId)
    {
        return await _http.GetFromJsonAsync<List<AccountHistoryDto>>($"api/v1/accounts/{accountId}/history") ?? new List<AccountHistoryDto>();
    }

    public async Task<AccountDto?> CreateAccountAsync(CreateAccountDto request)
    {
        var requestMessage = new HttpRequestMessage(HttpMethod.Post, "api/v1/accounts");
        if (!string.IsNullOrWhiteSpace(request.SystemId))
        {
            requestMessage.Headers.Add("x-system-id", request.SystemId);
        }
        requestMessage.Content = JsonContent.Create(request);

        var response = await _http.SendAsync(requestMessage);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<AccountDto>() : null;
    }

    public async Task<bool> UpdateAccountAsync(Guid id, UpdateAccountDto request)
    {
        var response = await _http.PutAsJsonAsync($"api/v1/accounts/{id}", request);
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> DeleteAccountAsync(Guid id)
    {
        var response = await _http.DeleteAsync($"api/v1/accounts/{id}");
        return response.IsSuccessStatusCode;
    }

    // --- REWARDS ---
    public async Task<List<RewardDto>> GetActiveRewardsAsync(string systemId)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "api/v1/rewards/active");
        request.Headers.Add("x-system-id", systemId);

        var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return new List<RewardDto>();
        }

        return await response.Content.ReadFromJsonAsync<List<RewardDto>>() ?? new List<RewardDto>();
    }

    public async Task<PagedResult<RewardDto>?> GetRewardsAsync(RewardSearchFilterDto filter)
    {
        var query = $"?page={filter.Page}&pageSize={filter.PageSize}";
        if (!string.IsNullOrEmpty(filter.SystemId)) query += $"&systemId={filter.SystemId}";
        if (filter.IsActive.HasValue) query += $"&isActive={filter.IsActive.Value}";
        if (!string.IsNullOrEmpty(filter.SearchTerm)) query += $"&searchTerm={filter.SearchTerm}";

        return await _http.GetFromJsonAsync<PagedResult<RewardDto>>($"api/v1/rewards{query}");
    }

    public async Task<RewardDto?> CreateRewardAsync(string systemId, CreateRewardDto request)
    {
        var requestMessage = new HttpRequestMessage(HttpMethod.Post, "api/v1/rewards");
        requestMessage.Headers.Add("x-system-id", systemId);
        requestMessage.Content = JsonContent.Create(request);

        var response = await _http.SendAsync(requestMessage);
        await EnsureSuccessAsync(response, "Failed to create reward.");
        return await response.Content.ReadFromJsonAsync<RewardDto>();
    }

    public async Task<bool> UpdateRewardAsync(Guid id, UpdateRewardDto request)
    {
        var response = await _http.PutAsJsonAsync($"api/v1/rewards/{id}", request);
        await EnsureSuccessAsync(response, "Failed to update reward.");
        return true;
    }

    public async Task<bool> DeleteRewardAsync(Guid id)
    {
        var response = await _http.DeleteAsync($"api/v1/rewards/{id}");
        await EnsureSuccessAsync(response, "Failed to delete reward.");
        return true;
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
        
        var errorContent = await response.Content.ReadAsStringAsync();
        throw new Exception(errorContent);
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

        var errorContent = await response.Content.ReadAsStringAsync();
        throw new Exception(errorContent);
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, string fallbackMessage)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var message = await ReadErrorMessageAsync(response, fallbackMessage);
        throw new InvalidOperationException(message);
    }

    private static async Task<string> ReadErrorMessageAsync(HttpResponseMessage response, string fallbackMessage)
    {
        var content = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(content))
        {
            return fallbackMessage;
        }

        return content.Trim().Trim('"');
    }
}

// Wrapper responses for simple anonymous types returned by endpoints
public class EventProcessRequest
{
    public string ExternalUserId { get; set; } = string.Empty;
    public string EventKey { get; set; } = string.Empty;
    public decimal EventValue { get; set; }
    public string ReferenceId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public object? Metadata { get; set; }
}

public class RedemptionClaimRequest
{
    public string ExternalUserId { get; set; } = string.Empty;
    public Guid RewardId { get; set; }
    public string? Notes { get; set; }
}

public class DashboardStatsResponse
{
    public int SystemsCount { get; set; }
    public int UserCount { get; set; }
    public int RulesCount { get; set; }
    public int PendingRedemptions { get; set; }
}

public class DashboardInsightsResponse
{
    public int IssuedPoints { get; set; }
    public int RedeemedPoints { get; set; }
    public int NetPointsMovement { get; set; }
    public double AveragePendingAgeHours { get; set; }
    public double OldestPendingAgeHours { get; set; }
    public List<DashboardTopItemDto> TopEventKeys { get; set; } = new();
    public List<DashboardTopItemDto> TopRewards { get; set; } = new();
}

public class DashboardTopItemDto
{
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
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

public class UpdateRuleDto
{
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
    public int PointCost { get; set; }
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
    public string? Password { get; set; }
}

public class CreateSystemRequest
{
    public string SystemId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Password { get; set; }
}

public class UpdateSystemRequest
{
    public string DisplayName { get; set; } = string.Empty;
    public string? Password { get; set; }
}

public class SystemSearchFilterDto
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;
    public string? SearchTerm { get; set; }
}

// === GENERIC DATATYPES ===
public class PagedResult<T>
{
    public IEnumerable<T> Items { get; set; } = Enumerable.Empty<T>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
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

public class LoyaltyAccountResponse
{
    public Guid AccountId { get; set; }
    public string ExternalUserId { get; set; } = string.Empty;
    public int CurrentBalance { get; set; }
    public int LifetimePoints { get; set; }
    public string Tier { get; set; } = string.Empty;
}

public class AccountHistoryDto
{
    public long Id { get; set; }
    public Guid AccountId { get; set; }
    public string ExternalUserId { get; set; } = string.Empty;
    public int PointDelta { get; set; }
    public string EventKey { get; set; } = string.Empty;
    public string ReferenceId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public Guid? RewardId { get; set; }
    public string? RewardName { get; set; }
    public string? RedemptionStatus { get; set; }
    public DateTime? RedeemedAt { get; set; }
}

public class AccountDto
{
    public Guid Id { get; set; }
    public string? SystemId { get; set; }
    public string ExternalUserId { get; set; } = string.Empty;
    public int CurrentBalance { get; set; }
    public int LifetimePoints { get; set; }
    public string? Tier { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CreateAccountDto
{
    public string SystemId { get; set; } = string.Empty;
    public string ExternalUserId { get; set; } = string.Empty;
    public string? Tier { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
}

public class UpdateAccountDto
{
    public string? Tier { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
}

public class AccountSearchFilterDto
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? SystemId { get; set; }
    public string? Tier { get; set; }
    public string? SearchTerm { get; set; }
}

public class RewardDto
{
    public Guid Id { get; set; }
    public string SystemId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int PointCost { get; set; }
    public int StockQuantity { get; set; }
    public bool IsActive { get; set; }
}

public class CreateRewardDto
{
    public string SystemId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int PointCost { get; set; }
    public int? StockQuantity { get; set; }
}

public class UpdateRewardDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int PointCost { get; set; }
    public int? StockQuantity { get; set; }
    public bool IsActive { get; set; }
}

public class RewardSearchFilterDto
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? SystemId { get; set; }
    public string? SearchTerm { get; set; }
    public bool? IsActive { get; set; }
}

public class RedemptionSearchFilterDto
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? SystemId { get; set; }
    public string? SearchTerm { get; set; }
    public string? Status { get; set; }
}

public class PendingRedemptionSearchFilterDto
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? SystemId { get; set; }
}

public class LedgerSearchFilterDto
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? SystemId { get; set; }
    public string UserId { get; set; } = string.Empty;
}

public class RuleSearchFilterDto
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? SystemId { get; set; }
    public string? EventKey { get; set; }
}

public class ReconciliationReportDto
{
    public string SystemName { get; set; } = string.Empty;
    public string SystemId { get; set; } = string.Empty;
    public string ExternalUserId { get; set; } = string.Empty;
    public int StoredBalance { get; set; }
    public int LedgerBalance { get; set; }
    public int Difference { get; set; }
    public string Status { get; set; } = string.Empty;
}
