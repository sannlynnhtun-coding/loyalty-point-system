using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace LoyaltySystem.Api.Features.EventProcessing;

public interface ILoyaltyEventService
{
    Task<int> ProcessEventAsync(string systemId, EventProcessRequest req);
}

public class LoyaltyEventService : ILoyaltyEventService
{
    private readonly AppDbContext _dbContext;

    public LoyaltyEventService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<int> ProcessEventAsync(string systemId, EventProcessRequest req)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        try
        {
            if (string.IsNullOrWhiteSpace(req.ExternalUserId) || string.IsNullOrWhiteSpace(req.EventKey))
            {
                throw new InvalidOperationException("ExternalUserId and EventKey are required.");
            }

            if (req.EventValue < 0)
            {
                throw new InvalidOperationException("EventValue cannot be negative.");
            }

            // 1. Get Account or Create
            var account = await _dbContext.LoyaltyAccounts
                .FirstOrDefaultAsync(a => a.SystemId == systemId && a.ExternalUserId == req.ExternalUserId);

            if (account == null)
            {
                account = new LoyaltyAccount
                {
                    SystemId = systemId,
                    ExternalUserId = req.ExternalUserId,
                    Mobile = req.Mobile,
                    Email = req.Email,
                    CurrentBalance = 0,
                    LifetimePoints = 0,
                    Tier = "Bronze"
                };
                _dbContext.LoyaltyAccounts.Add(account);
                await _dbContext.SaveChangesAsync(); // Save to generate ID
            }
            
            // 1.5 Idempotency Check
            if (!string.IsNullOrEmpty(req.ReferenceId))
            {
                var existingLedger = await _dbContext.LoyaltyLedgers
                    .FirstOrDefaultAsync(l => l.AccountId == account.Id 
                                           && l.EventKey == req.EventKey 
                                           && l.ReferenceId == req.ReferenceId);
                
                if (existingLedger != null)
                {
                    // Already processed, return current balance idempotently
                    await transaction.RollbackAsync();
                    return account.CurrentBalance ?? 0;
                }
            }

            // 2. Calculate Points via Rule
            var rule = await _dbContext.LoyaltyRules
                .FirstOrDefaultAsync(r => r.SystemId == systemId && r.EventKey == req.EventKey && r.Status == "Published");

            if (rule == null)
            {
                throw new InvalidOperationException($"No active rule found for event {req.EventKey} in system {systemId}");
            }

            int pointsToAward = 0;
            if (rule.CalculationType == "Ratio")
            {
                // Floor the value
                pointsToAward = (int)Math.Floor(req.EventValue / (rule.Value == 0 ? 1 : rule.Value));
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
                EventKey = req.EventKey,
                ReferenceId = string.IsNullOrEmpty(req.ReferenceId) ? null : req.ReferenceId,
                Description = string.IsNullOrEmpty(req.Description) ? $"Awarded {pointsToAward} points for {req.EventKey}" : req.Description,
                ExpiryDate = DateTime.UtcNow.AddYears(1),
                RemainingPoints = pointsToAward,
                Metadata = req.Metadata != null ? System.Text.Json.JsonSerializer.Serialize(req.Metadata) : null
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
