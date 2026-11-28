using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Accounts;

public partial class AccountService
{
    public async Task<bool> UpdateAccountAsync(Guid id, string systemId, UpdateAccountDto dto)
    {
        var account = await _dbContext.LoyaltyAccounts
            .FirstOrDefaultAsync(account => account.Id == id && account.SystemId == systemId);
        if (account == null) return false;

        account.FullName = dto.FullName?.Trim();
        account.Tier = dto.Tier;
        account.Mobile = dto.Mobile;
        account.Email = dto.Email;
        account.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();
        return true;
    }
}
