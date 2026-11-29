using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

namespace LoyaltySystem.App.Services;

public class LoyaltyApiClient
{
    private readonly HttpClient _http;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public LoyaltyApiClient(HttpClient http, IHttpContextAccessor httpContextAccessor)
    {
        _http = http;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<AdminSessionDto?> LoginAdminAsync(AdminLoginRequest request)
    {
        var response = await _http.PostAsJsonAsync("api/v1/admin/auth/login", request);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<AdminSessionDto>();
    }

    public async Task<AdminMeResponse?> GetAdminMeAsync(string? token = null)
    {
        var request = CreateRequest(HttpMethod.Get, "api/v1/admin/auth/me", admin: true);
        if (token != null) request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<AdminMeResponse>();
    }

    public async Task LogoutAdminAsync()
    {
        var request = CreateRequest(HttpMethod.Post, "api/v1/admin/auth/logout", admin: true);
        var response = await _http.SendAsync(request);
        await EnsureSuccessAsync(response, "Failed to log out.");
    }

    public async Task<DashboardStatsResponse?> GetDashboardStatsAsync(string? systemId = null)
    {
        var request = CreateRequest(HttpMethod.Get, "api/v1/admin/stats", admin: true, systemId: systemId);
        var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<DashboardStatsResponse>();
    }

    public async Task<DashboardInsightsResponse?> GetDashboardInsightsAsync(int days, string? systemId = null)
    {
        var request = CreateRequest(HttpMethod.Get, $"api/v1/admin/dashboard/insights?days={days}", admin: true, systemId: systemId);
        var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<DashboardInsightsResponse>();
    }

    public async Task<List<AdminRuleDto>> GetRulesAsync(string? systemId = null)
    {
        var request = CreateRequest(HttpMethod.Get, "api/v1/admin/rules", admin: true, systemId: systemId);
        var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return [];
        }

        return await response.Content.ReadFromJsonAsync<List<AdminRuleDto>>() ?? [];
    }

    public async Task<AdminRuleDto?> CreateRuleAsync(AdminRuleDto rule)
    {
        var request = CreateRequest(HttpMethod.Post, "api/v1/admin/rules", admin: true, systemId: rule.SystemId);
        request.Content = JsonContent.Create(rule);
        var response = await _http.SendAsync(request);
        await EnsureSuccessAsync(response, "Failed to create rule.");
        return await response.Content.ReadFromJsonAsync<AdminRuleDto>();
    }

    public async Task<bool> UpdateRuleAsync(int ruleId, UpdateRuleDto rule)
    {
        var request = CreateRequest(HttpMethod.Put, $"api/v1/admin/rules/{ruleId}", admin: true, systemId: rule.SystemId);
        request.Content = JsonContent.Create(rule);
        var response = await _http.SendAsync(request);
        await EnsureSuccessAsync(response, "Failed to update rule.");
        return true;
    }

    public async Task<AdminRuleDto?> PublishRuleAsync(int ruleId, string systemId)
    {
        var request = CreateRequest(HttpMethod.Post, $"api/v1/admin/rules/{ruleId}/publish", admin: true, systemId: systemId);
        var response = await _http.SendAsync(request);
        await EnsureSuccessAsync(response, "Failed to publish rule.");
        return await response.Content.ReadFromJsonAsync<AdminRuleDto>();
    }

    public async Task<bool> DeleteRuleAsync(int ruleId, string systemId)
    {
        var request = CreateRequest(HttpMethod.Delete, $"api/v1/admin/rules/{ruleId}", admin: true, systemId: systemId);
        var response = await _http.SendAsync(request);
        await EnsureSuccessAsync(response, "Failed to delete rule.");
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

        var request = CreateRequest(HttpMethod.Get, $"api/v1/admin/rules/paged{query}", admin: true);
        var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<PagedResult<AdminRuleDto>>();
    }

    public async Task<PagedResult<AdminRedemptionDto>?> GetPendingRedemptionsAsync(PendingRedemptionSearchFilterDto filter)
    {
        var query = $"?page={filter.Page}&pageSize={filter.PageSize}";
        var request = CreateRequest(HttpMethod.Get, $"api/v1/admin/redemptions/pending{query}", admin: true, systemId: filter.SystemId);
        var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<PagedResult<AdminRedemptionDto>>();
    }

    public async Task UpdateRedemptionStatusAsync(Guid id, string systemId, string newStatus, string? staffNote = null, string? reason = null)
    {
        var request = CreateRequest(HttpMethod.Put, $"api/v1/admin/redemptions/{id}/status", admin: true, systemId: systemId);
        request.Content = JsonContent.Create(new UpdateRedemptionStatusRequest
        {
            Status = newStatus,
            StaffNote = staffNote,
            Reason = reason
        });

        var response = await _http.SendAsync(request);
        await EnsureSuccessAsync(response, "Failed to update reward claim.");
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

        var request = CreateRequest(HttpMethod.Get, $"api/v1/admin/redemptions/history{query}", admin: true);
        var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<PagedResult<AdminRedemptionDto>>();
    }

    public async Task<PagedResult<AdminLedgerEntryDto>?> SearchLedgerPagedAsync(LedgerSearchFilterDto filter)
    {
        var query = $"?userId={Uri.EscapeDataString(filter.UserId)}&page={filter.Page}&pageSize={filter.PageSize}";
        if (!string.IsNullOrEmpty(filter.SystemId))
        {
            query += $"&systemId={Uri.EscapeDataString(filter.SystemId)}";
        }

        var request = CreateRequest(HttpMethod.Get, $"api/v1/admin/ledger/search-paged{query}", admin: true);
        var response = await _http.SendAsync(request);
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

        var request = CreateRequest(HttpMethod.Get, $"api/v1/admin/ledger/search?{query}", admin: true);
        var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return [];
        }

        return await response.Content.ReadFromJsonAsync<List<AdminLedgerEntryDto>>() ?? [];
    }

    public async Task<List<ReconciliationReportDto>> RunReconciliationAsync(string? systemId = null, bool autoRepair = false)
    {
        var query = $"?autoRepair={autoRepair}";
        if (!string.IsNullOrEmpty(systemId))
        {
            query += $"&systemId={Uri.EscapeDataString(systemId)}";
        }

        var request = CreateRequest(HttpMethod.Post, $"api/v1/admin/reconcile{query}", admin: true);
        var response = await _http.SendAsync(request);
        await EnsureSuccessAsync(response, "Failed to run reconciliation.");
        return await response.Content.ReadFromJsonAsync<List<ReconciliationReportDto>>() ?? [];
    }

    public async Task<List<ReconciliationReportDto>> CheckBalancesAsync(string? systemId = null)
    {
        var query = string.IsNullOrWhiteSpace(systemId) ? string.Empty : $"?systemId={Uri.EscapeDataString(systemId)}";
        var request = CreateRequest(HttpMethod.Post, $"api/v1/admin/reconcile/check{query}", admin: true);
        var response = await _http.SendAsync(request);
        await EnsureSuccessAsync(response, "Failed to check balances.");
        return await response.Content.ReadFromJsonAsync<List<ReconciliationReportDto>>() ?? [];
    }

    public async Task<List<ReconciliationReportDto>> RepairBalancesAsync(string? systemId = null)
    {
        var query = string.IsNullOrWhiteSpace(systemId) ? string.Empty : $"?systemId={Uri.EscapeDataString(systemId)}";
        var request = CreateRequest(HttpMethod.Post, $"api/v1/admin/reconcile/repair{query}", admin: true);
        var response = await _http.SendAsync(request);
        await EnsureSuccessAsync(response, "Failed to repair balances.");
        return await response.Content.ReadFromJsonAsync<List<ReconciliationReportDto>>() ?? [];
    }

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
        var request = CreateRequest(HttpMethod.Get, $"api/v1/admin/customers/quick-lookup{qs}", admin: true, systemId: systemId);
        var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<QuickLookupResponse>();
    }

    public async Task<PointAdjustmentResponse?> AdjustPointsAsync(PointAdjustmentRequest requestDto)
    {
        var request = CreateRequest(HttpMethod.Post, "api/v1/admin/points/adjust", admin: true);
        request.Content = JsonContent.Create(requestDto);
        var response = await _http.SendAsync(request);
        await EnsureSuccessAsync(response, "Failed to adjust points.");
        return await response.Content.ReadFromJsonAsync<PointAdjustmentResponse>();
    }

    public async Task<RewardStockAdjustmentResponse?> AdjustRewardStockAsync(Guid rewardId, RewardStockAdjustmentRequest requestDto)
    {
        var request = CreateRequest(HttpMethod.Post, $"api/v1/admin/rewards/{rewardId}/stock-adjustments", admin: true);
        request.Content = JsonContent.Create(requestDto);
        var response = await _http.SendAsync(request);
        await EnsureSuccessAsync(response, "Failed to restock reward.");
        return await response.Content.ReadFromJsonAsync<RewardStockAdjustmentResponse>();
    }

    public async Task<RotateApiKeyResponse?> RotateSystemApiKeyAsync(string systemId)
    {
        var request = CreateRequest(HttpMethod.Post, $"api/v1/admin/systems/{Uri.EscapeDataString(systemId)}/rotate-api-key", admin: true);
        var response = await _http.SendAsync(request);
        await EnsureSuccessAsync(response, "Failed to rotate API key.");
        return await response.Content.ReadFromJsonAsync<RotateApiKeyResponse>();
    }

    public async Task<DailyReportResponse?> GetDailyReportAsync(DateTime? date = null)
    {
        var query = date.HasValue ? $"?date={Uri.EscapeDataString(date.Value.ToString("yyyy-MM-dd"))}" : string.Empty;
        var request = CreateRequest(HttpMethod.Get, $"api/v1/admin/reports/daily{query}", admin: true);
        var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<DailyReportResponse>();
    }

    // --- SYSTEMS ---
    public async Task<List<SystemDto>> GetSystemsAsync()
    {
        var request = CreateRequest(HttpMethod.Get, "api/v1/systems", admin: true);
        var response = await _http.SendAsync(request);
        await EnsureSuccessAsync(response, "Failed to load systems.");
        return await response.Content.ReadFromJsonAsync<List<SystemDto>>() ?? [];
    }

    public async Task<SystemDto?> CreateSystemAsync(CreateSystemRequest request)
    {
        var message = CreateRequest(HttpMethod.Post, "api/v1/systems", admin: true);
        message.Content = JsonContent.Create(request);
        var response = await _http.SendAsync(message);
        if (response.IsSuccessStatusCode)
        {
            return await response.Content.ReadFromJsonAsync<SystemDto>();
        }

        return null;
    }

    public async Task<bool> DeleteSystemAsync(string systemId)
    {
        var request = CreateRequest(HttpMethod.Delete, $"api/v1/systems/{Uri.EscapeDataString(systemId)}", admin: true);
        var response = await _http.SendAsync(request);
        return response.IsSuccessStatusCode;
    }

    public async Task<PagedResult<SystemDto>?> GetSystemsPagedAsync(SystemSearchFilterDto filter)
    {
        var query = $"?page={filter.Page}&pageSize={filter.PageSize}";
        if (!string.IsNullOrEmpty(filter.SearchTerm))
        {
            query += $"&searchTerm={Uri.EscapeDataString(filter.SearchTerm)}";
        }

        var request = CreateRequest(HttpMethod.Get, $"api/v1/systems/paged{query}", admin: true);
        var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<PagedResult<SystemDto>>();
    }

    public async Task<bool> UpdateSystemAsync(string systemId, UpdateSystemRequest request)
    {
        var message = CreateRequest(HttpMethod.Put, $"api/v1/systems/{Uri.EscapeDataString(systemId)}", admin: true);
        message.Content = JsonContent.Create(request);
        var response = await _http.SendAsync(message);
        return response.IsSuccessStatusCode;
    }

    // --- ACCOUNTS ---
    public async Task<LoyaltyAccountResponse?> GetAccountAsync(string systemId, string apiKey, string userId)
    {
        var request = CreateRequest(HttpMethod.Get, $"api/v1/accounts/lookup/{Uri.EscapeDataString(userId)}", systemId: systemId, apiKey: apiKey);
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

        var request = CreateRequest(HttpMethod.Get, $"api/v1/accounts{query}", admin: true, systemId: filter.SystemId);
        var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<PagedResult<AccountDto>>();
    }

    public async Task<AccountDto?> GetAccountByIdAsync(Guid id, string systemId)
    {
        var request = CreateRequest(HttpMethod.Get, $"api/v1/accounts/{id}", admin: true, systemId: systemId);
        var response = await _http.SendAsync(request);
        if (response.IsSuccessStatusCode)
        {
            return await response.Content.ReadFromJsonAsync<AccountDto>();
        }

        return null;
    }

    public async Task<List<AccountHistoryDto>> GetAccountHistoryAsync(Guid accountId, string systemId)
    {
        var request = CreateRequest(HttpMethod.Get, $"api/v1/accounts/{accountId}/history", admin: true, systemId: systemId);
        var response = await _http.SendAsync(request);
        await EnsureSuccessAsync(response, "Failed to load point history.");
        return await response.Content.ReadFromJsonAsync<List<AccountHistoryDto>>() ?? [];
    }

    public async Task<AccountDto?> CreateAccountAsync(CreateAccountDto requestDto)
    {
        var request = CreateRequest(HttpMethod.Post, "api/v1/accounts", systemId: requestDto.SystemId);
        request.Content = JsonContent.Create(requestDto);

        var response = await _http.SendAsync(request);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<AccountDto>() : null;
    }

    public async Task<bool> UpdateAccountAsync(Guid id, string systemId, UpdateAccountDto request)
    {
        var message = CreateRequest(HttpMethod.Put, $"api/v1/accounts/{id}", admin: true, systemId: systemId);
        message.Content = JsonContent.Create(request);
        var response = await _http.SendAsync(message);
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> DeleteAccountAsync(Guid id, string systemId)
    {
        var request = CreateRequest(HttpMethod.Delete, $"api/v1/accounts/{id}", admin: true, systemId: systemId);
        var response = await _http.SendAsync(request);
        return response.IsSuccessStatusCode;
    }

    // --- REWARDS ---
    public async Task<List<RewardDto>> GetActiveRewardsAsync(string systemId, string apiKey)
    {
        var request = CreateRequest(HttpMethod.Get, "api/v1/rewards/active", systemId: systemId, apiKey: apiKey);
        var response = await _http.SendAsync(request);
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

        var request = CreateRequest(HttpMethod.Get, $"api/v1/rewards{query}", admin: true, systemId: filter.SystemId);
        var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<PagedResult<RewardDto>>();
    }

    public async Task<RewardDto?> CreateRewardAsync(string systemId, CreateRewardDto requestDto)
    {
        var request = CreateRequest(HttpMethod.Post, "api/v1/rewards", systemId: systemId);
        request.Content = JsonContent.Create(requestDto);

        var response = await _http.SendAsync(request);
        await EnsureSuccessAsync(response, "Failed to create reward.");
        return await response.Content.ReadFromJsonAsync<RewardDto>();
    }

    public async Task<bool> UpdateRewardAsync(Guid id, string systemId, UpdateRewardDto request)
    {
        var message = CreateRequest(HttpMethod.Put, $"api/v1/rewards/{id}", admin: true, systemId: systemId);
        message.Content = JsonContent.Create(request);
        var response = await _http.SendAsync(message);
        await EnsureSuccessAsync(response, "Failed to update reward.");
        return true;
    }

    public async Task<bool> DeleteRewardAsync(Guid id, string systemId)
    {
        var request = CreateRequest(HttpMethod.Delete, $"api/v1/rewards/{id}", admin: true, systemId: systemId);
        var response = await _http.SendAsync(request);
        await EnsureSuccessAsync(response, "Failed to delete reward.");
        return true;
    }

    // --- CONSUMER ACTIONS (Events & Redemptions) ---
    public async Task<int?> ProcessEventAsync(string systemId, string apiKey, EventProcessRequest requestDto)
    {
        var request = CreateRequest(HttpMethod.Post, "api/v1/events/process", systemId: systemId, apiKey: apiKey);
        request.Content = JsonContent.Create(requestDto);

        var response = await _http.SendAsync(request);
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
        var request = CreateRequest(HttpMethod.Post, "api/v1/redemption/claim", systemId: systemId, apiKey: apiKey);
        request.Content = JsonContent.Create(requestDto);

        var response = await _http.SendAsync(request);
        if (response.IsSuccessStatusCode)
        {
            var result = await response.Content.ReadFromJsonAsync<ClaimRewardResponse>();
            return result?.Success ?? false;
        }

        var errorContent = await response.Content.ReadAsStringAsync();
        throw new Exception(errorContent);
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string requestUri, bool admin = false, string? systemId = null, string? apiKey = null)
    {
        var request = new HttpRequestMessage(method, requestUri);

        if (!string.IsNullOrWhiteSpace(systemId))
        {
            request.Headers.Add("x-system-id", systemId);
        }

        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            request.Headers.Add("x-api-key", apiKey);
        }

        if (admin)
        {
            var token = _httpContextAccessor.HttpContext?.User?.FindFirst("admin_token")?.Value;
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }
        }

        return request;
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

public class AdminLoginRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class AdminSessionDto
{
    public List<string> Permissions { get; set; } = [];
    public Guid UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
}

public class AdminMeResponse
{
    public List<string> Permissions { get; set; } = [];
    public Guid UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}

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
    public string? ReferenceId { get; set; }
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
    public List<DashboardTrendPointDto> DailyPointMovement { get; set; } = [];
    public List<DashboardTopItemDto> TopEventKeys { get; set; } = [];
    public List<DashboardTopItemDto> TopRewards { get; set; } = [];
}

public class DashboardTrendPointDto
{
    public DateTime Date { get; set; }
    public int IssuedPoints { get; set; }
    public int RedeemedPoints { get; set; }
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
    public string Status { get; set; } = "Draft";
    public DateTime? PublishedAt { get; set; }
}

public class UpdateRuleDto
{
    public string SystemId { get; set; } = string.Empty;
    public string EventKey { get; set; } = string.Empty;
    public string CalculationType { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public bool IsActive { get; set; }
    public string? Status { get; set; }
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
    public string? HandledBy { get; set; }
    public DateTime? HandledAt { get; set; }
    public string? CancelReason { get; set; }
    public string? StaffNote { get; set; }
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
    public DateTime? LastApiKeyRotatedAt { get; set; }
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

public class RotateApiKeyResponse
{
    public string SystemId { get; set; } = string.Empty;
    public Guid? ApiKey { get; set; }
    public DateTime? LastRotated { get; set; }
}

public class SystemSearchFilterDto
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;
    public string? SearchTerm { get; set; }
}

public class PagedResult<T>
{
    public IEnumerable<T> Items { get; set; } = Enumerable.Empty<T>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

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
    public string? FullName { get; set; }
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
    public string? FullName { get; set; }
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
    public string? FullName { get; set; }
    public string? Tier { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
}

public class UpdateAccountDto
{
    public string? FullName { get; set; }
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
    public string? StockFilter { get; set; }
}

public class RewardStockAdjustmentRequest
{
    public int Quantity { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public class RewardStockAdjustmentResponse
{
    public Guid RewardId { get; set; }
    public int PreviousStock { get; set; }
    public int NewStock { get; set; }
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

public class UpdateRedemptionStatusRequest
{
    public string Status { get; set; } = string.Empty;
    public string? StaffNote { get; set; }
    public string? Reason { get; set; }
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
    public string? Status { get; set; }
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

public class QuickLookupQuery
{
    public string? ExternalUserId { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
}

public class QuickLookupRewardDto
{
    public Guid RewardId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int PointCost { get; set; }
    public int StockQuantity { get; set; }
}

public class QuickLookupResponse
{
    public Guid AccountId { get; set; }
    public string ExternalUserId { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public string? SystemId { get; set; }
    public int CurrentBalance { get; set; }
    public int LifetimePoints { get; set; }
    public string? Tier { get; set; }
    public List<AdminLedgerEntryDto> RecentPointHistory { get; set; } = [];
    public List<QuickLookupRewardDto> AvailableRewards { get; set; } = [];
    public List<AdminRedemptionDto> RecentClaims { get; set; } = [];
}

public class PointAdjustmentRequest
{
    public string ExternalUserId { get; set; } = string.Empty;
    public string? SystemId { get; set; }
    public string AdjustmentType { get; set; } = string.Empty;
    public int Points { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public class PointAdjustmentResponse
{
    public Guid AccountId { get; set; }
    public string ExternalUserId { get; set; } = string.Empty;
    public int PreviousBalance { get; set; }
    public int NewBalance { get; set; }
}

public class DailyReportResponse
{
    public DateTime Date { get; set; }
    public string? SystemId { get; set; }
    public int IssuedPoints { get; set; }
    public int RedeemedPoints { get; set; }
    public int PendingClaims { get; set; }
    public int LowStockRewards { get; set; }
}
