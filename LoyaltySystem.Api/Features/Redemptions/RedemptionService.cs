using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Redemptions;

public interface IRedemptionService
{
    Task<bool> ClaimRewardAsync(string systemId, string externalUserId, Guid rewardId);
}

public class RedemptionService : IRedemptionService
{
    private readonly AppDbContext _dbContext;

    public RedemptionService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> ClaimRewardAsync(string systemId, string externalUserId, Guid rewardId)
    {
        using var transaction = await _dbContext.Database.BeginTransactionAsync();

        try
        {
            var account = await _dbContext.LoyaltyAccounts
                .FirstOrDefaultAsync(a => a.SystemId == systemId && a.ExternalUserId == externalUserId);

            if (account == null)
                throw new InvalidOperationException("Account not found.");

            var reward = await _dbContext.LoyaltyRewards
                .FirstOrDefaultAsync(r => r.Id == rewardId && r.SystemId == systemId && (r.IsActive ?? true));

            if (reward == null)
                throw new InvalidOperationException("Reward not found or inactive.");

            if ((account.CurrentBalance ?? 0) < reward.PointCost)
            {
                throw new InvalidOperationException("Insufficient balance.");
            }

            // Deduct Points via FIFO
            int pointsToDeduct = reward.PointCost;
            
            var positiveLedgers = await _dbContext.LoyaltyLedgers
                .Where(l => l.AccountId == account.Id && l.RemainingPoints > 0)
                .OrderBy(l => l.ExpiryDate)
                .ToListAsync();

            foreach (var pl in positiveLedgers)
            {
                if (pointsToDeduct <= 0) break;

                if (pl.RemainingPoints <= pointsToDeduct)
                {
                    pointsToDeduct -= pl.RemainingPoints.Value;
                    pl.RemainingPoints = 0;
                }
                else
                {
                    pl.RemainingPoints -= pointsToDeduct;
                    pointsToDeduct = 0;
                }
            }

            account.CurrentBalance -= reward.PointCost;

            // Ledger Entry
            var ledgerEntry = new LoyaltyLedger
            {
                AccountId = account.Id,
                PointDelta = -reward.PointCost,
                EventKey = "REDEEM",
                Description = $"Exchanged points for {reward.Name}"
            };
            _dbContext.LoyaltyLedgers.Add(ledgerEntry);

            // Redemption Record
            var redemption = new LoyaltyRedemption
            {
                AccountId = account.Id,
                RewardId = reward.Id,
                Status = "Pending"
            };
            _dbContext.LoyaltyRedemptions.Add(redemption);

            await _dbContext.SaveChangesAsync();
            await transaction.CommitAsync();

            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}
