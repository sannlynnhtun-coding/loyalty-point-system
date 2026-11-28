using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Accounts;

public partial class AccountService
{
    public async Task<List<AccountHistoryDto>> GetAccountHistoryAsync(string accountIdOrExternalId, string? systemId = null)
    {
        Guid.TryParse(accountIdOrExternalId, out var accountIdGuid);

        var query = _dbContext.LoyaltyLedgers
            .Include(l => l.Account)
            .AsQueryable();

        if (!string.IsNullOrEmpty(systemId))
        {
            query = query.Where(l => l.Account != null && l.Account.SystemId == systemId && (
                                     (accountIdGuid != Guid.Empty && l.AccountId == accountIdGuid) ||
                                     l.Account.ExternalUserId == accountIdOrExternalId));
        }
        else
        {
            query = query.Where(l => (accountIdGuid != Guid.Empty && l.AccountId == accountIdGuid) ||
                                     (l.Account != null && l.Account.ExternalUserId == accountIdOrExternalId));
        }

        var history = await query
            .OrderByDescending(l => l.CreatedAt)
            .Select(l => new AccountHistoryDto
            {
                Id = l.Id,
                AccountId = l.AccountId ?? Guid.Empty,
                ExternalUserId = l.Account != null ? l.Account.ExternalUserId : "",
                PointDelta = l.PointDelta,
                EventKey = l.EventKey,
                ReferenceId = l.ReferenceId ?? "",
                Description = l.Description ?? "",
                CreatedAt = l.CreatedAt ?? DateTime.UtcNow
            })
            .ToListAsync();

        var redemptionIds = history
            .Where(h => h.EventKey.Equals("REDEEM", StringComparison.OrdinalIgnoreCase) &&
                        Guid.TryParse(h.ReferenceId, out _))
            .Select(h => Guid.Parse(h.ReferenceId))
            .Distinct()
            .ToList();

        if (redemptionIds.Count == 0)
        {
            return history;
        }

        var accountIds = history.Select(h => h.AccountId).Distinct().ToList();

        var redemptions = await _dbContext.LoyaltyRedemptions
            .Where(r => r.AccountId != null && accountIds.Contains(r.AccountId.Value) && redemptionIds.Contains(r.Id))
            .Include(r => r.Reward)
            .ToDictionaryAsync(r => r.Id);

        foreach (var item in history)
        {
            if (!Guid.TryParse(item.ReferenceId, out var redemptionId))
            {
                continue;
            }

            if (!redemptions.TryGetValue(redemptionId, out var redemption))
            {
                continue;
            }

            item.RewardId = redemption.RewardId;
            item.RewardName = redemption.Reward?.Name;
            item.RedemptionStatus = redemption.Status;
            item.RedeemedAt = redemption.RedeemedAt;
        }

        return history;
    }
}
