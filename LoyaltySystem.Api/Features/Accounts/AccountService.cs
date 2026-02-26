using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Accounts;

public interface IAccountService
{
    Task<LoyaltyAccountResponse?> GetAccountAsync(string systemId, string userId);
    Task<List<AccountHistoryDto>> GetAccountHistoryAsync(Guid accountId);
}

public class AccountService : IAccountService
{
    private readonly AppDbContext _dbContext;

    public AccountService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<LoyaltyAccountResponse?> GetAccountAsync(string systemId, string userId)
    {
        var account = await _dbContext.LoyaltyAccounts
            .FirstOrDefaultAsync(a => a.SystemId == systemId && a.ExternalUserId == userId);

        if (account == null) return null;

        return new LoyaltyAccountResponse
        {
            AccountId = account.Id,
            ExternalUserId = account.ExternalUserId,
            CurrentBalance = account.CurrentBalance ?? 0,
            LifetimePoints = account.LifetimePoints ?? 0,
            Tier = account.Tier ?? string.Empty
        };
    }

    public async Task<List<AccountHistoryDto>> GetAccountHistoryAsync(Guid accountId)
    {
        return await _dbContext.LoyaltyLedgers
            .Where(l => l.AccountId == accountId)
            .OrderByDescending(l => l.CreatedAt)
            .Select(l => new AccountHistoryDto
            {
                Id = l.Id,
                PointDelta = l.PointDelta,
                EventKey = l.EventKey,
                ReferenceId = l.ReferenceId ?? "",
                Description = l.Description ?? "",
                CreatedAt = l.CreatedAt
            })
            .ToListAsync();
    }
}
