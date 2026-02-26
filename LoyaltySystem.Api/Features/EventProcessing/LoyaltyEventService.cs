using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.EventProcessing;

public interface ILoyaltyEventService
{
    Task<int> ProcessEventAsync(string systemId, string externalUserId, string eventKey, decimal eventValue, string? referenceId, string? description);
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
                Description = description ?? $"Awarded {pointsToAward} points for {eventKey}",
                ExpiryDate = DateTime.UtcNow.AddYears(1),
                RemainingPoints = pointsToAward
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
}
