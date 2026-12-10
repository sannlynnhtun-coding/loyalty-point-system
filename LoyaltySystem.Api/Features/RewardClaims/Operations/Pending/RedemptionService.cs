using LoyaltySystem.Api.Features.Admin;
using static LoyaltySystem.Api.Features.Shared.Queries.AdminQueryProjections;
using System.Data;
using System.Linq.Expressions;
using System.Text.Json;
using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Redemptions;

public partial class RedemptionService
{
    public async Task<PagedResult<AdminRedemptionDto>> GetPendingRedemptionsPagedAsync(PendingRedemptionSearchFilterDto filter)
    {
        var query = dbContext.LoyaltyRedemptions
            .Include(r => r.Account)
            .Include(r => r.Reward)
            .Where(r => r.Status == "Pending" && (string.IsNullOrEmpty(filter.SystemId) || (r.Account != null && r.Account.SystemId == filter.SystemId)));

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(r => r.RedeemedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(RedemptionProjection(dbContext.Database.IsMySql()))
            .ToListAsync();

        return new PagedResult<AdminRedemptionDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = filter.Page,
            PageSize = filter.PageSize
        };
    }
}
