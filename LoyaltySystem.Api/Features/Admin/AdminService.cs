using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;
using Dapper;
using System.Data;

namespace LoyaltySystem.Api.Features.Admin;

public interface IAdminService
{
    Task<DashboardStatsResponse> GetDashboardStatsAsync(string? systemId = null);
    Task<DashboardInsightsResponse> GetDashboardInsightsAsync(string? systemId = null, int days = 7);
    Task<List<AdminRuleDto>> GetRulesAsync(string? systemId = null);
    Task<AdminRuleDto?> CreateRuleAsync(AdminRuleDto dto);
    Task<bool> UpdateRuleAsync(int ruleId, UpdateRuleDto dto);
    Task<PagedResult<AdminRedemptionDto>> GetPendingRedemptionsPagedAsync(PendingRedemptionSearchFilterDto filter);
    Task<PagedResult<AdminRedemptionDto>> GetRedemptionHistoryAsync(RedemptionSearchFilterDto filter);
    Task<bool> UpdateRedemptionStatusAsync(Guid id, string newStatus);
    Task<List<AdminLedgerEntryDto>> SearchLedgerAsync(string userId, string? systemId = null);
    Task<PagedResult<AdminLedgerEntryDto>> SearchLedgerPagedAsync(LedgerSearchFilterDto filter);
    Task<bool> DeleteRuleAsync(int ruleId);
    Task<PagedResult<AdminRuleDto>> GetRulesPagedAsync(RuleSearchFilterDto filter);
    Task<List<ReconciliationReportDto>> RunReconciliationAsync(string? systemId = null, bool autoRepair = false);
}

public class AdminService : IAdminService
{
    private readonly AppDbContext _dbContext;

    public AdminService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<DashboardStatsResponse> GetDashboardStatsAsync(string? systemId = null)
    {
        var systemsCount = string.IsNullOrEmpty(systemId)
            ? await _dbContext.LoyaltySystems.CountAsync()
            : await _dbContext.LoyaltySystems.CountAsync(s => s.SystemId == systemId);
        var userCount = await _dbContext.LoyaltyAccounts.CountAsync(a => string.IsNullOrEmpty(systemId) || a.SystemId == systemId);
        var rulesCount = await _dbContext.LoyaltyRules.CountAsync(r => r.IsActive == true && (string.IsNullOrEmpty(systemId) || r.SystemId == systemId));
        var pendingRedemptions = await _dbContext.LoyaltyRedemptions.Include(r => r.Account).CountAsync(r => r.Status == "Pending" && (string.IsNullOrEmpty(systemId) || (r.Account != null && r.Account.SystemId == systemId)));

        return new DashboardStatsResponse
        {
            SystemsCount = systemsCount,
            UserCount = userCount,
            RulesCount = rulesCount,
            PendingRedemptions = pendingRedemptions
        };
    }

    public async Task<DashboardInsightsResponse> GetDashboardInsightsAsync(string? systemId = null, int days = 7)
    {
        var safeDays = days is 1 or 7 or 30 ? days : 7;
        var rangeStart = DateTime.UtcNow.Date.AddDays(-(safeDays - 1));
        var now = DateTime.UtcNow;

        var ledgerQuery = _dbContext.LoyaltyLedgers
            .Include(l => l.Account)
            .Where(l => l.CreatedAt.HasValue && l.CreatedAt >= rangeStart);

        if (!string.IsNullOrEmpty(systemId))
        {
            ledgerQuery = ledgerQuery.Where(l => l.Account != null && l.Account.SystemId == systemId);
        }

        var issuedPoints = await ledgerQuery
            .Where(l => l.PointDelta > 0)
            .Select(l => (int?)l.PointDelta)
            .SumAsync() ?? 0;

        var redeemedPoints = await ledgerQuery
            .Where(l => l.PointDelta < 0)
            .Select(l => (int?)(-l.PointDelta))
            .SumAsync() ?? 0;

        var pendingQuery = _dbContext.LoyaltyRedemptions
            .Include(r => r.Account)
            .Where(r => r.Status == "Pending" && r.RedeemedAt.HasValue);

        if (!string.IsNullOrEmpty(systemId))
        {
            pendingQuery = pendingQuery.Where(r => r.Account != null && r.Account.SystemId == systemId);
        }

        var pendingAgeMinutes = await pendingQuery
            .Select(r => EF.Functions.DateDiffMinute(r.RedeemedAt!.Value, now))
            .ToListAsync();

        var averagePendingAgeHours = pendingAgeMinutes.Any() ? pendingAgeMinutes.Average() / 60d : 0d;
        var oldestPendingAgeHours = pendingAgeMinutes.Any() ? pendingAgeMinutes.Max() / 60d : 0d;

        var topEventKeys = await ledgerQuery
            .GroupBy(l => l.EventKey)
            .Select(g => new DashboardTopItemDto
            {
                Label = g.Key,
                Count = g.Count()
            })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Label)
            .Take(5)
            .ToListAsync();

        var redemptionQuery = _dbContext.LoyaltyRedemptions
            .Include(r => r.Account)
            .Include(r => r.Reward)
            .Where(r =>
                r.RedeemedAt.HasValue &&
                r.RedeemedAt >= rangeStart &&
                r.Reward != null &&
                r.Status != "Cancelled");

        if (!string.IsNullOrEmpty(systemId))
        {
            redemptionQuery = redemptionQuery.Where(r => r.Account != null && r.Account.SystemId == systemId);
        }

        var topRewards = await redemptionQuery
            .GroupBy(r => r.Reward!.Name)
            .Select(g => new DashboardTopItemDto
            {
                Label = g.Key,
                Count = g.Count()
            })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Label)
            .Take(5)
            .ToListAsync();

        return new DashboardInsightsResponse
        {
            IssuedPoints = issuedPoints,
            RedeemedPoints = redeemedPoints,
            NetPointsMovement = issuedPoints - redeemedPoints,
            AveragePendingAgeHours = Math.Round(averagePendingAgeHours, 1),
            OldestPendingAgeHours = Math.Round(oldestPendingAgeHours, 1),
            TopEventKeys = topEventKeys,
            TopRewards = topRewards
        };
    }

    public async Task<List<AdminRuleDto>> GetRulesAsync(string? systemId = null)
    {
        return await _dbContext.LoyaltyRules
            .Where(r => string.IsNullOrEmpty(systemId) || r.SystemId == systemId)
            .OrderByDescending(r => r.Id)
            .Select(r => new AdminRuleDto
            {
                Id = r.Id,
                SystemId = r.SystemId ?? string.Empty,
                EventKey = r.EventKey,
                CalculationType = r.CalculationType,
                Value = r.Value,
                IsActive = r.IsActive ?? false
            })
            .ToListAsync();
    }

    public async Task<AdminRuleDto?> CreateRuleAsync(AdminRuleDto dto)
    {
        var systemId = dto.SystemId ?? string.Empty;
        await EnsureSystemExistsAsync(systemId);

        var newRule = new LoyaltyRule
        {
            SystemId = systemId,
            EventKey = dto.EventKey,
            CalculationType = dto.CalculationType,
            Value = dto.Value,
            IsActive = true
        };

        _dbContext.LoyaltyRules.Add(newRule);
        await _dbContext.SaveChangesAsync();

        dto.Id = newRule.Id;
        return dto;
    }

    public async Task<bool> UpdateRuleAsync(int ruleId, UpdateRuleDto dto)
    {
        var rule = await _dbContext.LoyaltyRules.FindAsync(ruleId);
        if (rule == null) return false;

        var systemId = dto.SystemId ?? string.Empty;
        await EnsureSystemExistsAsync(systemId);

        rule.SystemId = systemId;
        rule.EventKey = dto.EventKey;
        rule.CalculationType = dto.CalculationType;
        rule.Value = dto.Value;
        rule.IsActive = dto.IsActive;

        await _dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<PagedResult<AdminRedemptionDto>> GetPendingRedemptionsPagedAsync(PendingRedemptionSearchFilterDto filter)
    {
        var query = _dbContext.LoyaltyRedemptions
            .Include(r => r.Account)
            .Include(r => r.Reward)
            .Where(r => r.Status == "Pending" && (string.IsNullOrEmpty(filter.SystemId) || (r.Account != null && r.Account.SystemId == filter.SystemId)));

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(r => r.RedeemedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(r => new AdminRedemptionDto
            {
                Id = r.Id,
                SystemId = r.Account != null ? r.Account.SystemId ?? "" : "",
                ExternalUserId = r.Account != null ? r.Account.ExternalUserId : "",
                RewardName = r.Reward != null ? r.Reward.Name : "",
                PointCost = r.Reward != null ? r.Reward.PointCost : 0,
                Status = r.Status ?? "Pending",
                RedeemedAt = r.RedeemedAt
            })
            .ToListAsync();

        return new PagedResult<AdminRedemptionDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<bool> UpdateRedemptionStatusAsync(Guid id, string newStatus)
    {
        if (newStatus is not ("Fulfilled" or "Cancelled"))
        {
            throw new InvalidOperationException("Reward claim can only be marked as Fulfilled or Cancelled.");
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        var claim = await _dbContext.LoyaltyRedemptions
            .Include(r => r.Account)
            .Include(r => r.Reward)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (claim == null) return false;

        if (!string.Equals(claim.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Only pending reward claims can be updated.");
        }

        if (newStatus == "Cancelled")
        {
            if (claim.Account == null || claim.Reward == null)
            {
                throw new InvalidOperationException("Cannot cancel this claim because customer or reward information is missing.");
            }

            claim.Account.CurrentBalance = (claim.Account.CurrentBalance ?? 0) + claim.Reward.PointCost;
            claim.Account.UpdatedAt = DateTime.UtcNow;
            claim.Reward.StockQuantity = (claim.Reward.StockQuantity ?? 0) + 1;

            _dbContext.LoyaltyLedgers.Add(new LoyaltyLedger
            {
                AccountId = claim.Account.Id,
                PointDelta = claim.Reward.PointCost,
                EventKey = "REDEEM_CANCELLED",
                ReferenceId = claim.Id.ToString(),
                Description = $"Refunded points for cancelled reward claim: {claim.Reward.Name}",
                ExpiryDate = DateTime.UtcNow.AddYears(1),
                RemainingPoints = claim.Reward.PointCost
            });
        }

        claim.Status = newStatus;
        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        return true;
    }

    public async Task<PagedResult<AdminRedemptionDto>> GetRedemptionHistoryAsync(RedemptionSearchFilterDto filter)
    {
        var query = _dbContext.LoyaltyRedemptions
            .Include(r => r.Account)
            .Include(r => r.Reward)
            .AsQueryable();

        if (!string.IsNullOrEmpty(filter.SystemId))
        {
            query = query.Where(r => r.Account != null && r.Account.SystemId == filter.SystemId);
        }

        if (!string.IsNullOrEmpty(filter.Status))
        {
            query = query.Where(r => r.Status == filter.Status);
        }

        if (!string.IsNullOrEmpty(filter.SearchTerm))
        {
            query = query.Where(r =>
                (r.Account != null && r.Account.ExternalUserId.Contains(filter.SearchTerm)) ||
                (r.Reward != null && r.Reward.Name != null && r.Reward.Name.Contains(filter.SearchTerm)));
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(r => r.RedeemedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(r => new AdminRedemptionDto
            {
                Id = r.Id,
                SystemId = r.Account != null ? r.Account.SystemId ?? "" : "",
                ExternalUserId = r.Account != null ? r.Account.ExternalUserId : "",
                RewardName = r.Reward != null ? r.Reward.Name : "",
                PointCost = r.Reward != null ? r.Reward.PointCost : 0,
                Status = r.Status ?? "Pending",
                RedeemedAt = r.RedeemedAt
            })
            .ToListAsync();

        return new PagedResult<AdminRedemptionDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<List<AdminLedgerEntryDto>> SearchLedgerAsync(string userId, string? systemId = null)
    {
        return await _dbContext.LoyaltyLedgers
            .Include(l => l.Account)
            .Where(l => l.Account != null && l.Account.ExternalUserId == userId && (string.IsNullOrEmpty(systemId) || l.Account.SystemId == systemId))
            .OrderByDescending(l => l.CreatedAt)
            .Select(l => new AdminLedgerEntryDto
            {
                Id = l.Id,
                SystemId = l.Account != null ? l.Account.SystemId ?? "" : "",
                PointDelta = l.PointDelta,
                EventKey = l.EventKey,
                ReferenceId = l.ReferenceId ?? "",
                Description = l.Description ?? "",
                CreatedAt = l.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<PagedResult<AdminLedgerEntryDto>> SearchLedgerPagedAsync(LedgerSearchFilterDto filter)
    {
        var query = _dbContext.LoyaltyLedgers
            .Include(l => l.Account)
            .Where(l => l.Account != null && l.Account.ExternalUserId == filter.UserId);

        if (!string.IsNullOrEmpty(filter.SystemId))
        {
            query = query.Where(l => l.Account != null && l.Account.SystemId == filter.SystemId);
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(l => l.CreatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(l => new AdminLedgerEntryDto
            {
                Id = l.Id,
                SystemId = l.Account != null ? l.Account.SystemId ?? "" : "",
                PointDelta = l.PointDelta,
                EventKey = l.EventKey,
                ReferenceId = l.ReferenceId ?? "",
                Description = l.Description ?? "",
                CreatedAt = l.CreatedAt
            })
            .ToListAsync();

        return new PagedResult<AdminLedgerEntryDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<List<ReconciliationReportDto>> RunReconciliationAsync(string? systemId = null, bool autoRepair = false)
    {
        var connection = _dbContext.Database.GetDbConnection();
        var results = await connection.QueryAsync<ReconciliationReportDto>(
            "sp_ReconcileLoyaltyBalances",
            new { SystemId = systemId, AutoRepair = autoRepair },
            commandType: CommandType.StoredProcedure);

        return results.ToList();
    }

    public async Task<bool> DeleteRuleAsync(int ruleId)
    {
        var rule = await _dbContext.LoyaltyRules.FindAsync(ruleId);
        if (rule == null) return false;

        _dbContext.LoyaltyRules.Remove(rule);
        await _dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<PagedResult<AdminRuleDto>> GetRulesPagedAsync(RuleSearchFilterDto filter)
    {
        var query = _dbContext.LoyaltyRules.AsQueryable();

        if (!string.IsNullOrEmpty(filter.SystemId))
        {
            query = query.Where(r => r.SystemId == filter.SystemId);
        }

        if (!string.IsNullOrEmpty(filter.EventKey))
        {
            query = query.Where(r => r.EventKey.Contains(filter.EventKey));
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(r => r.Id)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(r => new AdminRuleDto
            {
                Id = r.Id,
                SystemId = r.SystemId ?? string.Empty,
                EventKey = r.EventKey,
                CalculationType = r.CalculationType,
                Value = r.Value,
                IsActive = r.IsActive ?? false
            })
            .ToListAsync();

        return new PagedResult<AdminRuleDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = filter.Page,
            PageSize = filter.PageSize
        };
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
}
