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

    private static Expression<Func<LoyaltyRedemption, AdminRedemptionDto>> RedemptionProjection(bool isMySql) => r => new AdminRedemptionDto
    {
        Id = r.Id,
        SystemId = r.Account != null ? r.Account.SystemId ?? "" : "",
        ExternalUserId = r.Account != null ? r.Account.ExternalUserId : "",
        RewardName = r.Reward != null ? r.Reward.Name : "",
        PointCost = r.Account!.LoyaltyLedgers
            .Where(l => l.EventKey == "REDEEM"
                // MySQL casts the GUID using the connection collation. Compare the normalized IDs with an explicit collation.
                && (isMySql
                    ? l.ReferenceId!.ToLower() == EF.Functions.Collate(r.Id.ToString().ToLower(), "utf8mb4_bin")
                    : l.ReferenceId!.ToLower() == r.Id.ToString().ToLower())
                && l.PointDelta < 0)
            .Select(l => (int?)-l.PointDelta)
            .FirstOrDefault() ?? (r.Reward != null ? r.Reward.PointCost : 0),
        Status = r.Status ?? "Pending",
        RedeemedAt = r.RedeemedAt,
        HandledBy = r.HandledBy,
        HandledAt = r.HandledAt,
        CancelReason = r.CancelReason,
        StaffNote = r.StaffNote
    };

    private static readonly Expression<Func<LoyaltyLedger, AdminLedgerEntryDto>> LedgerProjection = l => new AdminLedgerEntryDto
    {
        Id = l.Id,
        SystemId = l.Account != null ? l.Account.SystemId ?? "" : "",
        PointDelta = l.PointDelta,
        EventKey = l.EventKey,
        ReferenceId = l.ReferenceId ?? "",
        Description = l.Description ?? "",
        CreatedAt = l.CreatedAt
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
}
