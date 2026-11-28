using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Accounts;

public partial class AccountService
{
    public async Task<AccountDto> CreateAccountAsync(string systemId, CreateAccountDto dto)
    {
        var account = new LoyaltyAccount
        {
            Id = Guid.NewGuid(),
            SystemId = systemId,
            ExternalUserId = dto.ExternalUserId,
            FullName = dto.FullName?.Trim(),
            Tier = dto.Tier ?? "Bronze",
            CurrentBalance = 0,
            LifetimePoints = 0,
            Mobile = dto.Mobile,
            Email = dto.Email,
            UpdatedAt = DateTime.UtcNow
        };

        _dbContext.LoyaltyAccounts.Add(account);
        await _dbContext.SaveChangesAsync();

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
