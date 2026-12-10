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
}
