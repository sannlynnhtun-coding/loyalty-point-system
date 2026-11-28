using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Systems;

public partial class SystemService
{
    public async Task<bool> DeleteSystemAsync(string systemId)
    {
        var system = await _dbContext.LoyaltySystems
            .Include(s => s.LoyaltyRules)
            .Include(s => s.LoyaltyRewards)
            .Include(s => s.LoyaltyAccounts)
            .FirstOrDefaultAsync(s => s.SystemId == systemId);

        if (system == null) return false;

        // Manual cascade for related entities since DB schema doesn't follow strict cascades
        _dbContext.LoyaltyRules.RemoveRange(system.LoyaltyRules);
        _dbContext.LoyaltyRewards.RemoveRange(system.LoyaltyRewards);

        // Accounts have ledgers and redemptions
        foreach (var account in system.LoyaltyAccounts)
        {
            var ledgers = await _dbContext.LoyaltyLedgers.Where(l => l.AccountId == account.Id).ToListAsync();
            _dbContext.LoyaltyLedgers.RemoveRange(ledgers);

            var redemptions = await _dbContext.LoyaltyRedemptions.Where(r => r.AccountId == account.Id).ToListAsync();
            _dbContext.LoyaltyRedemptions.RemoveRange(redemptions);
        }
        _dbContext.LoyaltyAccounts.RemoveRange(system.LoyaltyAccounts);

        _dbContext.LoyaltySystems.Remove(system);

        await _dbContext.SaveChangesAsync();
        return true;
    }
}
