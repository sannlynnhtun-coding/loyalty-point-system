using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Accounts;

public partial class AccountService
{
    public async Task<bool> DeleteAccountAsync(Guid id, string systemId)
    {
        var account = await _dbContext.LoyaltyAccounts
            .FirstOrDefaultAsync(account => account.Id == id && account.SystemId == systemId);
        if (account == null) return false;

        _dbContext.LoyaltyAccounts.Remove(account);
        await _dbContext.SaveChangesAsync();
        return true;
    }
}
