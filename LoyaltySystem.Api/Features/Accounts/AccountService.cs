using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Accounts;

public interface IAccountService
{
    Task<LoyaltyAccountResponse?> GetAccountAsync(string systemId, string userId);
    Task<List<AccountHistoryDto>> GetAccountHistoryAsync(string accountIdOrExternalId, string? systemId = null);
    
    // CRUD + Pagination
    Task<PagedResult<AccountDto>> GetAccountsAsync(AccountSearchFilterDto filter);
    Task<AccountDto?> GetAccountByIdAsync(Guid id, string systemId);
    Task<AccountDto> CreateAccountAsync(string systemId, CreateAccountDto dto);
    Task<bool> UpdateAccountAsync(Guid id, string systemId, UpdateAccountDto dto);
    Task<bool> DeleteAccountAsync(Guid id, string systemId);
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
            FullName = account.FullName,
            CurrentBalance = account.CurrentBalance ?? 0,
            LifetimePoints = account.LifetimePoints ?? 0,
            Tier = account.Tier ?? string.Empty
        };
    }

    public async Task<List<AccountHistoryDto>> GetAccountHistoryAsync(string accountIdOrExternalId, string? systemId = null)
    {
        Guid.TryParse(accountIdOrExternalId, out var accountIdGuid);

        var query = _dbContext.LoyaltyLedgers
            .Include(l => l.Account)
            .AsQueryable();

        if (!string.IsNullOrEmpty(systemId))
        {
            query = query.Where(l => l.Account != null && l.Account.SystemId == systemId && (
                                     (accountIdGuid != Guid.Empty && l.AccountId == accountIdGuid) || 
                                     l.Account.ExternalUserId == accountIdOrExternalId));
        }
        else
        {
            query = query.Where(l => (accountIdGuid != Guid.Empty && l.AccountId == accountIdGuid) || 
                                     (l.Account != null && l.Account.ExternalUserId == accountIdOrExternalId));
        }

        var history = await query
            .OrderByDescending(l => l.CreatedAt)
            .Select(l => new AccountHistoryDto
            {
                Id = l.Id,
                AccountId = l.AccountId ?? Guid.Empty,
                ExternalUserId = l.Account != null ? l.Account.ExternalUserId : "",
                PointDelta = l.PointDelta,
                EventKey = l.EventKey,
                ReferenceId = l.ReferenceId ?? "",
                Description = l.Description ?? "",
                CreatedAt = l.CreatedAt ?? DateTime.UtcNow
            })
            .ToListAsync();

        var redemptionIds = history
            .Where(h => h.EventKey.Equals("REDEEM", StringComparison.OrdinalIgnoreCase) &&
                        Guid.TryParse(h.ReferenceId, out _))
            .Select(h => Guid.Parse(h.ReferenceId))
            .Distinct()
            .ToList();

        if (redemptionIds.Count == 0)
        {
            return history;
        }

        var accountIds = history.Select(h => h.AccountId).Distinct().ToList();

        var redemptions = await _dbContext.LoyaltyRedemptions
            .Where(r => r.AccountId != null && accountIds.Contains(r.AccountId.Value) && redemptionIds.Contains(r.Id))
            .Include(r => r.Reward)
            .ToDictionaryAsync(r => r.Id);

        foreach (var item in history)
        {
            if (!Guid.TryParse(item.ReferenceId, out var redemptionId))
            {
                continue;
            }

            if (!redemptions.TryGetValue(redemptionId, out var redemption))
            {
                continue;
            }

            item.RewardId = redemption.RewardId;
            item.RewardName = redemption.Reward?.Name;
            item.RedemptionStatus = redemption.Status;
            item.RedeemedAt = redemption.RedeemedAt;
        }

        return history;
    }

    public async Task<PagedResult<AccountDto>> GetAccountsAsync(AccountSearchFilterDto filter)
    {
        var query = _dbContext.LoyaltyAccounts.AsQueryable();

        if (!string.IsNullOrEmpty(filter.SystemId))
        {
            query = query.Where(a => a.SystemId == filter.SystemId);
        }

        if (!string.IsNullOrEmpty(filter.Tier))
        {
            query = query.Where(a => a.Tier == filter.Tier);
        }

        if (!string.IsNullOrEmpty(filter.SearchTerm))
        {
            query = query.Where(a => a.ExternalUserId.Contains(filter.SearchTerm) ||
                                     (a.FullName != null && a.FullName.Contains(filter.SearchTerm)) ||
                                     (a.Email != null && a.Email.Contains(filter.SearchTerm)) ||
                                     (a.Mobile != null && a.Mobile.Contains(filter.SearchTerm)));
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(a => a.UpdatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(a => new AccountDto
            {
                Id = a.Id,
                SystemId = a.SystemId,
                ExternalUserId = a.ExternalUserId,
                FullName = a.FullName,
                CurrentBalance = a.CurrentBalance ?? 0,
                LifetimePoints = a.LifetimePoints ?? 0,
                Tier = a.Tier,
                Mobile = a.Mobile,
                Email = a.Email,
                UpdatedAt = a.UpdatedAt
            })
            .ToListAsync();

        return new PagedResult<AccountDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = filter.Page,
            PageSize = filter.PageSize
        };
    }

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
