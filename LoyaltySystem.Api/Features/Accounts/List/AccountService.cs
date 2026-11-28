using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Accounts;

public partial class AccountService
{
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
}
