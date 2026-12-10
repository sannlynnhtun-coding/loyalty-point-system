using static LoyaltySystem.Api.Features.Shared.Queries.AdminQueryProjections;
using System.Data;
using System.Linq.Expressions;
using System.Text.Json;
using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Admin;

public interface IAdminService
{
    Task<DashboardStatsResponse> GetDashboardStatsAsync(string? systemId = null);
    Task<DashboardInsightsResponse> GetDashboardInsightsAsync(string? systemId = null, int days = 7);
    Task<List<AdminRuleDto>> GetRulesAsync(string? systemId = null);
    Task<AdminRuleDto?> CreateRuleAsync(AdminRuleDto dto);
    Task<bool> UpdateRuleAsync(int ruleId, string systemId, UpdateRuleDto dto);
    Task<PagedResult<AdminRedemptionDto>> GetPendingRedemptionsPagedAsync(PendingRedemptionSearchFilterDto filter);
    Task<PagedResult<AdminRedemptionDto>> GetRedemptionHistoryAsync(RedemptionSearchFilterDto filter);
    Task<Result<bool>> UpdateRedemptionStatusAsync(
        Guid id,
        string systemId,
        string newStatus,
        string handledBy,
        string? staffNote,
        string? reason,
        CancellationToken cancellationToken);
    Task<List<AdminLedgerEntryDto>> SearchLedgerAsync(string userId, string? systemId = null);
    Task<PagedResult<AdminLedgerEntryDto>> SearchLedgerPagedAsync(LedgerSearchFilterDto filter);
    Task<bool> DeleteRuleAsync(int ruleId, string systemId);
    Task<PagedResult<AdminRuleDto>> GetRulesPagedAsync(RuleSearchFilterDto filter);
    Task<List<ReconciliationReportDto>> RunReconciliationAsync(string? systemId = null, bool autoRepair = false);
    Task<QuickLookupResponse?> QuickLookupAsync(QuickLookupQuery query, string? defaultSystemId = null);
    Task<PointAdjustmentResponse> AdjustPointsAsync(PointAdjustmentRequest request, AdminPrincipalContext actor, string? defaultSystemId = null);
    Task<RewardStockAdjustmentResponse> AdjustRewardStockAsync(Guid rewardId, RewardStockAdjustmentRequest request, AdminPrincipalContext actor, string? defaultSystemId = null);
    Task<RotateApiKeyResponse?> RotateApiKeyAsync(string systemId);
    Task<DailyReportResponse> GetDailyReportAsync(DateTime? date, string? systemId = null, int lowStockThreshold = 5);
    Task<AdminRuleDto?> PublishRuleAsync(int ruleId, string? defaultSystemId = null);
}

public partial class AdminService : IAdminService
{
    private readonly AppDbContext _dbContext;
    private readonly ILogger<AdminService> _logger;
    private static readonly Expression<Func<LoyaltyRule, AdminRuleDto>> RuleProjection = r => new AdminRuleDto
    {
        Id = r.Id,
        SystemId = r.SystemId ?? string.Empty,
        EventKey = r.EventKey,
        CalculationType = r.CalculationType,
        Value = r.Value,
        IsActive = r.IsActive ?? false,
        Status = string.IsNullOrWhiteSpace(r.Status) ? "Draft" : r.Status!,
        PublishedAt = r.PublishedAt
    };

    public AdminService(AppDbContext dbContext, ILogger<AdminService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    private async Task ArchiveOtherPublishedRulesAsync(LoyaltyRule publishedRule)
    {
        var siblings = await _dbContext.LoyaltyRules
            .Where(x =>
                x.Id != publishedRule.Id &&
                x.SystemId == publishedRule.SystemId &&
                x.EventKey == publishedRule.EventKey &&
                x.Status == "Published")
            .ToListAsync();

        if (!siblings.Any())
        {
            return;
        }

        foreach (var sibling in siblings)
        {
            sibling.Status = "Archived";
            sibling.IsActive = false;
        }

        await _dbContext.SaveChangesAsync();
    }

    private async Task EnsureSystemExistsAsync(string systemId)
    {
        var system = await _dbContext.LoyaltySystems.FindAsync(systemId);
        if (system != null)
        {
            return;
        }

        _dbContext.LoyaltySystems.Add(new LoyaltySystem.Database.AppDbContextModels.LoyaltySystem
        {
            SystemId = systemId,
            DisplayName = systemId
        });

        await _dbContext.SaveChangesAsync();
    }

    private static string ResolveSystemId(string? requestedSystemId, string? defaultSystemId)
    {
        if (!string.IsNullOrWhiteSpace(requestedSystemId))
        {
            return requestedSystemId.Trim();
        }

        return string.IsNullOrWhiteSpace(defaultSystemId) ? string.Empty : defaultSystemId.Trim();
    }

    private static string NormalizeRuleStatus(string? requestedStatus, string defaultStatus)
    {
        if (string.IsNullOrWhiteSpace(requestedStatus))
        {
            return defaultStatus;
        }

        if (requestedStatus.Equals("Published", StringComparison.OrdinalIgnoreCase))
        {
            return "Published";
        }

        if (requestedStatus.Equals("Archived", StringComparison.OrdinalIgnoreCase))
        {
            return "Archived";
        }

        return "Draft";
    }

public Task<DashboardStatsResponse> GetDashboardStatsAsync(string? systemId = null) => new LoyaltySystem.Api.Features.Admin.DashboardQueryService(_dbContext).GetDashboardStatsAsync(systemId);

public Task<DashboardInsightsResponse> GetDashboardInsightsAsync(string? systemId = null, int days = 7) => new LoyaltySystem.Api.Features.Admin.DashboardQueryService(_dbContext).GetDashboardInsightsAsync(systemId, days);

public Task<DailyReportResponse> GetDailyReportAsync(DateTime? date, string? systemId = null, int lowStockThreshold = 5) => new LoyaltySystem.Api.Features.Admin.ReportService(_dbContext).GetDailyReportAsync(date, systemId, lowStockThreshold);

public Task<List<AdminLedgerEntryDto>> SearchLedgerAsync(string userId, string? systemId = null) => new LoyaltySystem.Api.Features.Admin.LedgerQueryService(_dbContext).SearchLedgerAsync(userId, systemId);

public Task<PagedResult<AdminLedgerEntryDto>> SearchLedgerPagedAsync(LedgerSearchFilterDto filter) => new LoyaltySystem.Api.Features.Admin.LedgerQueryService(_dbContext).SearchLedgerPagedAsync(filter);

public Task<List<ReconciliationReportDto>> RunReconciliationAsync(string? systemId = null, bool autoRepair = false) => new LoyaltySystem.Api.Features.Admin.ReconciliationService(_dbContext).RunReconciliationAsync(systemId, autoRepair);

public Task<QuickLookupResponse?> QuickLookupAsync(QuickLookupQuery query, string? defaultSystemId = null) => new LoyaltySystem.Api.Features.Accounts.AccountService(_dbContext).QuickLookupAsync(query, defaultSystemId);
}
