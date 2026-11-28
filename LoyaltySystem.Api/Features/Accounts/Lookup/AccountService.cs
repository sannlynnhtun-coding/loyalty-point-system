using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Accounts;

public partial class AccountService
{
    public async Task<LoyaltyAccountResponse?> GetAccountAsync(string systemId, string userId)
    {
        var account = await _dbContext.LoyaltyAccounts
            .FirstOrDefaultAsync(a => a.SystemId == systemId && a.ExternalUserId == userId);

        if (account == null) return null;

        return new LoyaltyAccountResponse
        {
            AccountId = account.Id,
            ExternalUserId = account.ExternalUserId,
            FullName = account.FullName,
            CurrentBalance = account.CurrentBalance ?? 0,
            LifetimePoints = account.LifetimePoints ?? 0,
            Tier = account.Tier ?? string.Empty
        };
    }
}
