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

    public AdminService(AppDbContext dbContext, ILogger<AdminService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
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

public Task<DashboardStatsResponse> GetDashboardStatsAsync(string? systemId = null) => new LoyaltySystem.Api.Features.Admin.DashboardQueryService(_dbContext).GetDashboardStatsAsync(systemId);

public Task<DashboardInsightsResponse> GetDashboardInsightsAsync(string? systemId = null, int days = 7) => new LoyaltySystem.Api.Features.Admin.DashboardQueryService(_dbContext).GetDashboardInsightsAsync(systemId, days);

public Task<DailyReportResponse> GetDailyReportAsync(DateTime? date, string? systemId = null, int lowStockThreshold = 5) => new LoyaltySystem.Api.Features.Admin.ReportService(_dbContext).GetDailyReportAsync(date, systemId, lowStockThreshold);

public Task<List<AdminLedgerEntryDto>> SearchLedgerAsync(string userId, string? systemId = null) => new LoyaltySystem.Api.Features.Admin.LedgerQueryService(_dbContext).SearchLedgerAsync(userId, systemId);

public Task<PagedResult<AdminLedgerEntryDto>> SearchLedgerPagedAsync(LedgerSearchFilterDto filter) => new LoyaltySystem.Api.Features.Admin.LedgerQueryService(_dbContext).SearchLedgerPagedAsync(filter);

public Task<List<ReconciliationReportDto>> RunReconciliationAsync(string? systemId = null, bool autoRepair = false) => new LoyaltySystem.Api.Features.Admin.ReconciliationService(_dbContext).RunReconciliationAsync(systemId, autoRepair);

public Task<QuickLookupResponse?> QuickLookupAsync(QuickLookupQuery query, string? defaultSystemId = null) => new LoyaltySystem.Api.Features.Accounts.AccountService(_dbContext).QuickLookupAsync(query, defaultSystemId);

public Task<List<AdminRuleDto>> GetRulesAsync(string? systemId = null) => new LoyaltySystem.Api.Features.Admin.PointRuleService(_dbContext).GetRulesAsync(systemId);

public Task<PagedResult<AdminRuleDto>> GetRulesPagedAsync(RuleSearchFilterDto filter) => new LoyaltySystem.Api.Features.Admin.PointRuleService(_dbContext).GetRulesPagedAsync(filter);

public Task<AdminRuleDto?> CreateRuleAsync(AdminRuleDto dto) => new LoyaltySystem.Api.Features.Admin.PointRuleService(_dbContext).CreateRuleAsync(dto);

public Task<bool> UpdateRuleAsync(int ruleId, string systemId, UpdateRuleDto dto) => new LoyaltySystem.Api.Features.Admin.PointRuleService(_dbContext).UpdateRuleAsync(ruleId, systemId, dto);

public Task<AdminRuleDto?> PublishRuleAsync(int ruleId, string? defaultSystemId = null) => new LoyaltySystem.Api.Features.Admin.PointRuleService(_dbContext).PublishRuleAsync(ruleId, defaultSystemId);

public Task<bool> DeleteRuleAsync(int ruleId, string systemId) => new LoyaltySystem.Api.Features.Admin.PointRuleService(_dbContext).DeleteRuleAsync(ruleId, systemId);

public Task<PointAdjustmentResponse> AdjustPointsAsync(PointAdjustmentRequest request, AdminPrincipalContext actor, string? defaultSystemId = null) => new LoyaltySystem.Api.Features.Accounts.AccountService(_dbContext).AdjustPointsAsync(request, actor, defaultSystemId);

public Task<RewardStockAdjustmentResponse> AdjustRewardStockAsync(Guid rewardId, RewardStockAdjustmentRequest request, AdminPrincipalContext actor, string? defaultSystemId = null) => new LoyaltySystem.Api.Features.Rewards.RewardService(_dbContext).AdjustRewardStockAsync(rewardId, request, actor, defaultSystemId);

public Task<RotateApiKeyResponse?> RotateApiKeyAsync(string systemId) => new LoyaltySystem.Api.Features.Systems.SystemService(_dbContext).RotateApiKeyAsync(systemId);

public Task<PagedResult<AdminRedemptionDto>> GetPendingRedemptionsPagedAsync(PendingRedemptionSearchFilterDto filter) => new LoyaltySystem.Api.Features.Redemptions.RedemptionService(_dbContext, Microsoft.Extensions.Logging.Abstractions.NullLogger<LoyaltySystem.Api.Features.Redemptions.RedemptionService>.Instance).GetPendingRedemptionsPagedAsync(filter);

public Task<PagedResult<AdminRedemptionDto>> GetRedemptionHistoryAsync(RedemptionSearchFilterDto filter) => new LoyaltySystem.Api.Features.Redemptions.RedemptionService(_dbContext, Microsoft.Extensions.Logging.Abstractions.NullLogger<LoyaltySystem.Api.Features.Redemptions.RedemptionService>.Instance).GetRedemptionHistoryAsync(filter);

public Task<Result<bool>> UpdateRedemptionStatusAsync(
        Guid id,
        string systemId,
        string newStatus,
        string handledBy,
        string? staffNote,
        string? reason,
        CancellationToken cancellationToken) => new LoyaltySystem.Api.Features.Redemptions.RedemptionService(_dbContext, Microsoft.Extensions.Logging.Abstractions.NullLogger<LoyaltySystem.Api.Features.Redemptions.RedemptionService>.Instance).UpdateRedemptionStatusAsync(id, systemId, newStatus, handledBy, staffNote, reason, cancellationToken);
}
