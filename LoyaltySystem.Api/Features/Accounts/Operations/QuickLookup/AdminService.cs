using LoyaltySystem.Api.Features.Admin;
using static LoyaltySystem.Api.Features.Shared.Queries.AdminQueryProjections;
using System.Data;
using System.Linq.Expressions;
using System.Text.Json;
using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Accounts;

public partial class AccountService
{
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
            .Select(RedemptionProjection(_dbContext.Database.IsMySql()))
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
}
