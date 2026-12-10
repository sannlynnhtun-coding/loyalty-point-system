using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Accounts;

public partial class AccountService
{
    public async Task<AccountDto?> GetAccountByIdAsync(Guid id, string systemId)
    {
        var account = await _dbContext.LoyaltyAccounts
            .FirstOrDefaultAsync(account => account.Id == id && account.SystemId == systemId);
        if (account == null) return null;

        return new AccountDto
        {
            Id = account.Id,
            SystemId = account.SystemId,
            ExternalUserId = account.ExternalUserId,
            FullName = account.FullName,
            CurrentBalance = account.CurrentBalance ?? 0,
            LifetimePoints = account.LifetimePoints ?? 0,
            Tier = account.Tier,
            Mobile = account.Mobile,
            Email = account.Email,
            UpdatedAt = account.UpdatedAt
        };
    }
}
