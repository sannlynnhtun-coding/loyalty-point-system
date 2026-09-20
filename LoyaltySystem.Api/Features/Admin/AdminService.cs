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
    Task<bool> UpdateRedemptionStatusAsync(Guid id, string systemId, string newStatus, string handledBy, string? staffNote, string? reason);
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

public class AdminService : IAdminService
{
    private readonly AppDbContext _dbContext;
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

    private static readonly Expression<Func<LoyaltyRedemption, AdminRedemptionDto>> RedemptionProjection = r => new AdminRedemptionDto
    {
        Id = r.Id,
        SystemId = r.Account != null ? r.Account.SystemId ?? "" : "",
        ExternalUserId = r.Account != null ? r.Account.ExternalUserId : "",
        RewardName = r.Reward != null ? r.Reward.Name : "",
        PointCost = r.Reward != null ? r.Reward.PointCost : 0,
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
        var rulesCount = await _dbContext.LoyaltyRules.CountAsync(r => r.Status == "Published" && (string.IsNullOrEmpty(systemId) || r.SystemId == systemId));
        var pendingRedemptions = await _dbContext.LoyaltyRedemptions
            .Include(r => r.Account)
            .CountAsync(r => r.Status == "Pending" && (string.IsNullOrEmpty(systemId) || (r.Account != null && r.Account.SystemId == systemId)));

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

        // Keep the aggregation in a small, single range query and fill empty days below.
        // A continuous timeline makes quiet days as legible as busy ones on the dashboard.
        var dailyLedgerRows = await ledgerQuery
            .Select(l => new { Date = l.CreatedAt!.Value, l.PointDelta })
            .ToListAsync();

        var dailyTotals = dailyLedgerRows
            .GroupBy(l => l.Date.Date)
            .ToDictionary(
                g => g.Key,
                g => new
                {
                    Issued = g.Where(l => l.PointDelta > 0).Sum(l => l.PointDelta),
                    Redeemed = g.Where(l => l.PointDelta < 0).Sum(l => -l.PointDelta)
                });

        var dailyPointMovement = Enumerable.Range(0, safeDays)
            .Select(offset =>
            {
                var date = rangeStart.AddDays(offset);
                var totals = dailyTotals.GetValueOrDefault(date);
                return new DashboardTrendPointDto
                {
                    Date = date,
                    IssuedPoints = totals?.Issued ?? 0,
                    RedeemedPoints = totals?.Redeemed ?? 0
                };
            })
            .ToList();

        var pendingQuery = _dbContext.LoyaltyRedemptions
            .Include(r => r.Account)
            .Where(r => r.Status == "Pending" && r.RedeemedAt.HasValue);

        if (!string.IsNullOrEmpty(systemId))
        {
            pendingQuery = pendingQuery.Where(r => r.Account != null && r.Account.SystemId == systemId);
        }

        var pendingRedeemedAt = await pendingQuery
            .Select(r => r.RedeemedAt!.Value)
            .ToListAsync();
        var pendingAgeMinutes = pendingRedeemedAt
            .Select(redeemedAt => (now - redeemedAt).TotalMinutes)
            .ToList();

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
            DailyPointMovement = dailyPointMovement,
            TopEventKeys = topEventKeys,
            TopRewards = topRewards
        };
    }

    public async Task<List<AdminRuleDto>> GetRulesAsync(string? systemId = null)
    {
        return await _dbContext.LoyaltyRules
            .Where(r => string.IsNullOrEmpty(systemId) || r.SystemId == systemId)
            .OrderByDescending(r => r.Id)
            .Select(RuleProjection)
            .ToListAsync();
    }

    public async Task<AdminRuleDto?> CreateRuleAsync(AdminRuleDto dto)
    {
        var systemId = (dto.SystemId ?? string.Empty).Trim();
        if (!await _dbContext.LoyaltySystems.AnyAsync(system => system.SystemId == systemId))
        {
            throw new InvalidOperationException("Selected system does not exist.");
        }

        var status = NormalizeRuleStatus(dto.Status, defaultStatus: "Draft");
        var initialStatus = status == "Published" ? "Draft" : status;
        var newRule = new LoyaltyRule
        {
            SystemId = systemId,
            EventKey = dto.EventKey.Trim(),
            CalculationType = dto.CalculationType,
            Value = dto.Value,
            IsActive = initialStatus == "Published",
            Status = initialStatus,
            PublishedAt = initialStatus == "Published" ? DateTime.UtcNow : null
        };

        _dbContext.LoyaltyRules.Add(newRule);
        await _dbContext.SaveChangesAsync();

        if (status == "Published")
        {
            return await PublishRuleAsync(newRule.Id, systemId);
        }

        return await _dbContext.LoyaltyRules
            .Where(x => x.Id == newRule.Id)
            .Select(RuleProjection)
            .FirstOrDefaultAsync();
    }

    public async Task<bool> UpdateRuleAsync(int ruleId, string systemId, UpdateRuleDto dto)
    {
        var rule = await _dbContext.LoyaltyRules
            .FirstOrDefaultAsync(candidate => candidate.Id == ruleId && candidate.SystemId == systemId);
        if (rule == null)
        {
            return false;
        }

        if (!string.Equals(dto.SystemId?.Trim(), systemId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Rules cannot be moved between systems.");
        }

        rule.EventKey = dto.EventKey.Trim();
        rule.CalculationType = dto.CalculationType;
        rule.Value = dto.Value;

        var requestedStatus = NormalizeRuleStatus(dto.Status, dto.IsActive ? "Published" : "Draft");
        if (requestedStatus == "Published")
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync();
            var siblings = await _dbContext.LoyaltyRules
                .Where(x =>
                    x.Id != rule.Id &&
                    x.SystemId == rule.SystemId &&
                    x.EventKey == rule.EventKey &&
                    x.Status == "Published")
                .ToListAsync();

            foreach (var sibling in siblings)
            {
                sibling.Status = "Archived";
                sibling.IsActive = false;
            }

            rule.Status = "Published";
            rule.IsActive = true;
            rule.PublishedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync();
            await transaction.CommitAsync();
            return true;
        }

        rule.Status = requestedStatus;
        rule.IsActive = false;
        if (requestedStatus != "Published")
        {
            rule.PublishedAt = null;
        }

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
            .Select(RedemptionProjection)
            .ToListAsync();

        return new PagedResult<AdminRedemptionDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<bool> UpdateRedemptionStatusAsync(Guid id, string systemId, string newStatus, string handledBy, string? staffNote, string? reason)
    {
        if (newStatus is not ("Fulfilled" or "Cancelled"))
        {
            throw new InvalidOperationException("Reward claim can only be marked as Fulfilled or Cancelled.");
        }

        if (newStatus == "Cancelled" && string.IsNullOrWhiteSpace(reason))
        {
            throw new InvalidOperationException("Cancellation reason is required.");
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var claim = await _dbContext.LoyaltyRedemptions
            .Include(r => r.Account)
            .Include(r => r.Reward)
            .FirstOrDefaultAsync(r => r.Id == id && r.Account != null && r.Account.SystemId == systemId);

        if (claim == null)
        {
            return false;
        }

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

            claim.CancelReason = reason?.Trim();
        }

        claim.Status = newStatus;
        claim.HandledBy = handledBy;
        claim.HandledAt = DateTime.UtcNow;
        claim.StaffNote = string.IsNullOrWhiteSpace(staffNote) ? null : staffNote.Trim();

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
            .Select(RedemptionProjection)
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
            .Select(LedgerProjection)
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
            .Select(LedgerProjection)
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
        var accountQuery = _dbContext.LoyaltyAccounts
            .Where(account => account.System != null);

        if (!string.IsNullOrWhiteSpace(systemId))
        {
            accountQuery = accountQuery.Where(account => account.SystemId == systemId);
        }

        await using var transaction = autoRepair
            ? await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable)
            : null;

        var rows = await accountQuery
            .Select(account => new
            {
                Account = account,
                SystemName = account.System!.DisplayName,
                SystemId = account.SystemId!,
                StoredBalance = account.CurrentBalance ?? 0,
                LedgerBalance = account.LoyaltyLedgers.Sum(ledger => (int?)ledger.PointDelta) ?? 0
            })
            .OrderBy(row => row.SystemId)
            .ThenBy(row => row.Account.ExternalUserId)
            .ToListAsync();

        var results = rows
            .Select(row => new ReconciliationReportDto
            {
                SystemName = row.SystemName,
                SystemId = row.SystemId,
                ExternalUserId = row.Account.ExternalUserId,
                StoredBalance = row.StoredBalance,
                LedgerBalance = row.LedgerBalance,
                Difference = row.StoredBalance - row.LedgerBalance,
                Status = row.StoredBalance == row.LedgerBalance ? "Balanced" : "Mismatch"
            })
            .ToList();

        if (autoRepair)
        {
            var repairedAt = DateTime.UtcNow;

            for (var index = 0; index < rows.Count; index++)
            {
                var row = rows[index];
                if (row.StoredBalance == row.LedgerBalance)
                {
                    continue;
                }

                row.Account.CurrentBalance = row.LedgerBalance;
                row.Account.UpdatedAt = repairedAt;
                _dbContext.LoyaltyLedgers.Add(new LoyaltyLedger
                {
                    AccountId = row.Account.Id,
                    PointDelta = 0,
                    EventKey = "SYSTEM_RECONCILE",
                    Description = "Balance repaired from ledger total."
                });

                results[index].StoredBalance = row.LedgerBalance;
                results[index].Difference = 0;
                results[index].Status = "Repaired";
            }

            await _dbContext.SaveChangesAsync();
            await transaction!.CommitAsync();
        }

        return results;
    }

    public async Task<bool> DeleteRuleAsync(int ruleId, string systemId)
    {
        var rule = await _dbContext.LoyaltyRules
            .FirstOrDefaultAsync(candidate => candidate.Id == ruleId && candidate.SystemId == systemId);
        if (rule == null)
        {
            return false;
        }

        rule.Status = "Archived";
        rule.IsActive = false;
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

        if (!string.IsNullOrEmpty(filter.Status))
        {
            query = query.Where(r => r.Status == filter.Status);
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(r => r.Id)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(RuleProjection)
            .ToListAsync();

        return new PagedResult<AdminRuleDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<QuickLookupResponse?> QuickLookupAsync(QuickLookupQuery query, string? defaultSystemId = null)
    {
        if (string.IsNullOrWhiteSpace(query.ExternalUserId) &&
            string.IsNullOrWhiteSpace(query.Mobile) &&
            string.IsNullOrWhiteSpace(query.Email))
        {
            return null;
        }

        var accountQuery = _dbContext.LoyaltyAccounts.AsQueryable();

        if (!string.IsNullOrEmpty(defaultSystemId))
        {
            accountQuery = accountQuery.Where(x => x.SystemId == defaultSystemId);
        }

        if (!string.IsNullOrWhiteSpace(query.ExternalUserId))
        {
            accountQuery = accountQuery.Where(x => x.ExternalUserId == query.ExternalUserId.Trim());
        }

        if (!string.IsNullOrWhiteSpace(query.Mobile))
        {
            accountQuery = accountQuery.Where(x => x.Mobile == query.Mobile.Trim());
        }

        if (!string.IsNullOrWhiteSpace(query.Email))
        {
            accountQuery = accountQuery.Where(x => x.Email == query.Email.Trim());
        }

        var account = await accountQuery.OrderByDescending(x => x.UpdatedAt).FirstOrDefaultAsync();
        if (account == null)
        {
            return null;
        }

        var recentHistory = await _dbContext.LoyaltyLedgers
            .Where(x => x.AccountId == account.Id)
            .OrderByDescending(x => x.CreatedAt)
            .Take(10)
            .Select(LedgerProjection)
            .ToListAsync();

        var availableRewards = await _dbContext.LoyaltyRewards
            .Where(x => x.SystemId == account.SystemId && (x.IsActive ?? true) && (x.StockQuantity ?? 0) > 0)
            .OrderBy(x => x.PointCost)
            .Take(10)
            .Select(x => new QuickLookupRewardDto
            {
                RewardId = x.Id,
                Name = x.Name,
                PointCost = x.PointCost,
                StockQuantity = x.StockQuantity ?? 0
            })
            .ToListAsync();

        var recentClaims = await _dbContext.LoyaltyRedemptions
            .Where(x => x.AccountId == account.Id)
            .Include(x => x.Account)
            .Include(x => x.Reward)
            .OrderByDescending(x => x.RedeemedAt)
            .Take(10)
            .Select(RedemptionProjection)
            .ToListAsync();

        return new QuickLookupResponse
        {
            AccountId = account.Id,
            ExternalUserId = account.ExternalUserId,
            FullName = account.FullName,
            Mobile = account.Mobile,
            Email = account.Email,
            SystemId = account.SystemId,
            CurrentBalance = account.CurrentBalance ?? 0,
            LifetimePoints = account.LifetimePoints ?? 0,
            Tier = account.Tier,
            RecentPointHistory = recentHistory,
            AvailableRewards = availableRewards,
            RecentClaims = recentClaims
        };
    }

    public async Task<PointAdjustmentResponse> AdjustPointsAsync(PointAdjustmentRequest request, AdminPrincipalContext actor, string? defaultSystemId = null)
    {
        if (request.Points <= 0)
        {
            throw new InvalidOperationException("Points must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new InvalidOperationException("Reason is required.");
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var systemId = ResolveSystemId(request.SystemId, defaultSystemId);
        if (string.IsNullOrWhiteSpace(systemId))
        {
            throw new InvalidOperationException("Select a system before making manual point adjustments.");
        }
        var account = await FindAccountForAdjustmentAsync(systemId, request.ExternalUserId.Trim());
        if (account == null)
        {
            throw new InvalidOperationException("Customer not found for the selected system.");
        }

        var isDeduct = request.AdjustmentType.Equals("Deduct", StringComparison.OrdinalIgnoreCase);
        if (!isDeduct && !request.AdjustmentType.Equals("Add", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Adjustment type must be Add or Deduct.");
        }

        var previousBalance = account.CurrentBalance ?? 0;
        var delta = isDeduct ? -request.Points : request.Points;
        var newBalance = previousBalance + delta;
        if (newBalance < 0)
        {
            throw new InvalidOperationException("Cannot deduct points below zero balance.");
        }

        if (isDeduct)
        {
            var remainingToDeduct = request.Points;
            var pointLots = await _dbContext.LoyaltyLedgers
                .Where(ledger => ledger.AccountId == account.Id && ledger.RemainingPoints > 0)
                .OrderBy(ledger => ledger.ExpiryDate)
                .ThenBy(ledger => ledger.Id)
                .ToListAsync();

            foreach (var lot in pointLots)
            {
                if (remainingToDeduct == 0)
                {
                    break;
                }

                var available = lot.RemainingPoints ?? 0;
                var consumed = Math.Min(available, remainingToDeduct);
                lot.RemainingPoints = available - consumed;
                remainingToDeduct -= consumed;
            }

            if (remainingToDeduct != 0)
            {
                throw new InvalidOperationException("Point lots do not match the account balance; run reconciliation before deducting points.");
            }
        }

        account.CurrentBalance = newBalance;
        if (!isDeduct)
        {
            account.LifetimePoints = (account.LifetimePoints ?? 0) + request.Points;
        }

        account.UpdatedAt = DateTime.UtcNow;

        var metadata = JsonSerializer.Serialize(new
        {
            reason = request.Reason.Trim(),
            handledBy = actor.Username,
            role = actor.Role
        });

        _dbContext.LoyaltyLedgers.Add(new LoyaltyLedger
        {
            AccountId = account.Id,
            PointDelta = delta,
            EventKey = isDeduct ? "MANUAL_DEDUCT" : "MANUAL_ADD",
            ReferenceId = Guid.NewGuid().ToString("N"),
            Description = $"{(isDeduct ? "Deducted" : "Added")} {request.Points} points manually. Reason: {request.Reason.Trim()}",
            ExpiryDate = !isDeduct ? DateTime.UtcNow.AddYears(1) : null,
            RemainingPoints = !isDeduct ? request.Points : 0,
            Metadata = metadata
        });

        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        return new PointAdjustmentResponse
        {
            AccountId = account.Id,
            ExternalUserId = account.ExternalUserId,
            PreviousBalance = previousBalance,
            NewBalance = newBalance
        };
    }

    public async Task<RewardStockAdjustmentResponse> AdjustRewardStockAsync(Guid rewardId, RewardStockAdjustmentRequest request, AdminPrincipalContext actor, string? defaultSystemId = null)
    {
        if (request.Quantity <= 0)
        {
            throw new InvalidOperationException("Stock quantity must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new InvalidOperationException("Reason is required.");
        }

        var reward = await _dbContext.LoyaltyRewards.FirstOrDefaultAsync(x => x.Id == rewardId);
        if (reward == null)
        {
            throw new InvalidOperationException("Reward not found.");
        }

        var scopeSystemId = ResolveSystemId(null, defaultSystemId);
        if (!string.IsNullOrWhiteSpace(scopeSystemId) && !string.Equals(reward.SystemId, scopeSystemId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Reward does not belong to the selected system.");
        }

        var previousStock = reward.StockQuantity ?? 0;
        var newStock = previousStock + request.Quantity;
        reward.StockQuantity = newStock;

        _dbContext.RewardStockAdjustments.Add(new RewardStockAdjustment
        {
            RewardId = reward.Id,
            QuantityDelta = request.Quantity,
            Reason = request.Reason.Trim(),
            AdjustedByAdminUserId = actor.UserId,
            AdjustedAt = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync();

        return new RewardStockAdjustmentResponse
        {
            RewardId = reward.Id,
            PreviousStock = previousStock,
            NewStock = newStock
        };
    }

    public async Task<RotateApiKeyResponse?> RotateApiKeyAsync(string systemId)
    {
        var system = await _dbContext.LoyaltySystems.FindAsync(systemId);
        if (system == null)
        {
            return null;
        }

        system.ApiKey = Guid.NewGuid();
        system.LastApiKeyRotatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        return new RotateApiKeyResponse
        {
            SystemId = system.SystemId,
            ApiKey = system.ApiKey,
            LastRotated = system.LastApiKeyRotatedAt
        };
    }

    public async Task<DailyReportResponse> GetDailyReportAsync(DateTime? date, string? systemId = null, int lowStockThreshold = 5)
    {
        var day = (date ?? DateTime.UtcNow.Date).Date;
        var dayEnd = day.AddDays(1);

        var ledgerQuery = _dbContext.LoyaltyLedgers
            .Include(x => x.Account)
            .Where(x => x.CreatedAt >= day && x.CreatedAt < dayEnd);

        if (!string.IsNullOrEmpty(systemId))
        {
            ledgerQuery = ledgerQuery.Where(x => x.Account != null && x.Account.SystemId == systemId);
        }

        var issuedPoints = await ledgerQuery
            .Where(x => x.PointDelta > 0)
            .Select(x => (int?)x.PointDelta)
            .SumAsync() ?? 0;

        var redeemedPoints = await ledgerQuery
            .Where(x => x.PointDelta < 0)
            .Select(x => (int?)(-x.PointDelta))
            .SumAsync() ?? 0;

        var pendingClaimsQuery = _dbContext.LoyaltyRedemptions
            .Include(x => x.Account)
            .Where(x => x.Status == "Pending");

        if (!string.IsNullOrEmpty(systemId))
        {
            pendingClaimsQuery = pendingClaimsQuery.Where(x => x.Account != null && x.Account.SystemId == systemId);
        }

        var pendingClaims = await pendingClaimsQuery.CountAsync();

        var rewardsQuery = _dbContext.LoyaltyRewards.Where(x => (x.IsActive ?? true));
        if (!string.IsNullOrEmpty(systemId))
        {
            rewardsQuery = rewardsQuery.Where(x => x.SystemId == systemId);
        }

        var lowStockRewards = await rewardsQuery.CountAsync(x => (x.StockQuantity ?? 0) <= lowStockThreshold);

        return new DailyReportResponse
        {
            Date = day,
            SystemId = systemId,
            IssuedPoints = issuedPoints,
            RedeemedPoints = redeemedPoints,
            PendingClaims = pendingClaims,
            LowStockRewards = lowStockRewards
        };
    }

    public async Task<AdminRuleDto?> PublishRuleAsync(int ruleId, string? defaultSystemId = null)
    {
        var rule = await _dbContext.LoyaltyRules.FirstOrDefaultAsync(x => x.Id == ruleId);
        if (rule == null)
        {
            return null;
        }

        var scopeSystemId = rule.SystemId ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(defaultSystemId) && !string.Equals(rule.SystemId, defaultSystemId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Rule does not belong to selected system.");
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var targetEventKey = rule.EventKey;

        var existingPublished = await _dbContext.LoyaltyRules
            .Where(x => x.Id != rule.Id && x.SystemId == scopeSystemId && x.EventKey == targetEventKey && x.Status == "Published")
            .ToListAsync();

        foreach (var current in existingPublished)
        {
            current.Status = "Archived";
            current.IsActive = false;
        }

        rule.Status = "Published";
        rule.IsActive = true;
        rule.PublishedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        return await _dbContext.LoyaltyRules
            .Where(x => x.Id == rule.Id)
            .Select(RuleProjection)
            .FirstOrDefaultAsync();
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

    private async Task<LoyaltyAccount?> FindAccountForAdjustmentAsync(string? systemId, string externalUserId)
    {
        var query = _dbContext.LoyaltyAccounts.Where(x => x.ExternalUserId == externalUserId);

        if (!string.IsNullOrWhiteSpace(systemId))
        {
            query = query.Where(x => x.SystemId == systemId);
        }

        return await query.OrderByDescending(x => x.UpdatedAt).FirstOrDefaultAsync();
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
