using LoyaltySystem.Api.Features.Admin;
using static LoyaltySystem.Api.Features.Shared.Queries.AdminQueryProjections;
using System.Data;
using System.Linq.Expressions;
using System.Text.Json;
using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Admin;

public partial class DashboardQueryService
{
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
}
