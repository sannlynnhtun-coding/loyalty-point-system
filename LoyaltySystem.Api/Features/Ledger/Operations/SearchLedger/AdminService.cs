using LoyaltySystem.Api.Features.Admin;
using static LoyaltySystem.Api.Features.Shared.Queries.AdminQueryProjections;
using System.Data;
using System.Linq.Expressions;
using System.Text.Json;
using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Admin;

public partial class LedgerQueryService
{
    public async Task<List<AdminLedgerEntryDto>> SearchLedgerAsync(string userId, string? systemId = null)
    {
        return await _dbContext.LoyaltyLedgers
            .Include(l => l.Account)
            .Where(l => l.Account != null && l.Account.ExternalUserId == userId && (string.IsNullOrEmpty(systemId) || l.Account.SystemId == systemId))
            .OrderByDescending(l => l.CreatedAt)
            .Select(LedgerProjection)
            .ToListAsync();
    }

    public async Task<PagedResult<AdminLedgerEntryDto>> SearchLedgerPagedAsync(LedgerSearchFilterDto filter)
    {
        var query = _dbContext.LoyaltyLedgers
            .Include(l => l.Account)
            .Where(l => l.Account != null && l.Account.ExternalUserId == filter.UserId);

        if (!string.IsNullOrEmpty(filter.SystemId))
        {
            query = query.Where(l => l.Account != null && l.Account.SystemId == filter.SystemId);
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(l => l.CreatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(LedgerProjection)
            .ToListAsync();

        return new PagedResult<AdminLedgerEntryDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = filter.Page,
            PageSize = filter.PageSize
        };
    }
}
