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

public partial class ReportService
{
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
}
