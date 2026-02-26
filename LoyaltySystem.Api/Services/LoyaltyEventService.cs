using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Services;

public interface ILoyaltyEventService
{
    Task<int> ProcessEventAsync(string systemId, string externalUserId, string eventKey, decimal eventValue, string? referenceId, string? description);
    Task<bool> ClaimRewardAsync(string systemId, string externalUserId, Guid rewardId);
}

public class LoyaltyEventService : ILoyaltyEventService
{
    private readonly AppDbContext _dbContext;

    public LoyaltyEventService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<int> ProcessEventAsync(string systemId, string externalUserId, string eventKey, decimal eventValue, string? referenceId, string? description)
    {
        using var transaction = await _dbContext.Database.BeginTransactionAsync();

        try
        {
            // 1. Get Account or Create
            var account = await _dbContext.LoyaltyAccounts
                .FirstOrDefaultAsync(a => a.SystemId == systemId && a.ExternalUserId == externalUserId);

            if (account == null)
            {
                account = new LoyaltyAccount
                {
                    SystemId = systemId,
                    ExternalUserId = externalUserId,
                    CurrentBalance = 0,
                    LifetimePoints = 0,
                    Tier = "Bronze"
                };
                _dbContext.LoyaltyAccounts.Add(account);
                await _dbContext.SaveChangesAsync(); // Save to generate ID
            }

            // 2. Calculate Points via Rule
            var rule = await _dbContext.LoyaltyRules
                .FirstOrDefaultAsync(r => r.SystemId == systemId && r.EventKey == eventKey && (r.IsActive ?? true));

            if (rule == null)
            {
                throw new InvalidOperationException($"No active rule found for event {eventKey} in system {systemId}");
            }

            int pointsToAward = 0;
            if (rule.CalculationType == "Ratio")
            {
                // Floor the value
                pointsToAward = (int)Math.Floor(eventValue / (rule.Value == 0 ? 1 : rule.Value));
            }
            else if (rule.CalculationType == "Flat")
            {
                pointsToAward = (int)rule.Value;
            }

            if (pointsToAward <= 0)
            {
                // No points awarded
                await transaction.RollbackAsync();
                return account.CurrentBalance ?? 0;
            }

            // 3. Log to Ledger
            var ledgerEntry = new LoyaltyLedger
            {
                AccountId = account.Id,
                PointDelta = pointsToAward,
                EventKey = eventKey,
                ReferenceId = referenceId,
                Description = description ?? $"Awarded {pointsToAward} points for {eventKey}"
            };
            _dbContext.LoyaltyLedgers.Add(ledgerEntry);

            // 4. Update Wallet
            account.CurrentBalance = (account.CurrentBalance ?? 0) + pointsToAward;
            account.LifetimePoints = (account.LifetimePoints ?? 0) + pointsToAward;

            await _dbContext.SaveChangesAsync();
            await transaction.CommitAsync();

            return account.CurrentBalance ?? 0;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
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

            // Deduct Points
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
