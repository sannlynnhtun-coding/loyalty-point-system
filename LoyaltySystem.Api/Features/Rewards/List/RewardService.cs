using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Rewards;

public partial class RewardService
{
    public async Task<PagedResult<RewardDto>> GetRewardsAsync(RewardSearchFilterDto filter)
    {
        var query = _dbContext.LoyaltyRewards.AsQueryable();

        if (!string.IsNullOrEmpty(filter.SystemId))
        {
            query = query.Where(r => r.SystemId == filter.SystemId);
        }

        if (filter.IsActive.HasValue)
        {
            query = query.Where(r => r.IsActive == filter.IsActive.Value);
        }

        if (!string.IsNullOrEmpty(filter.SearchTerm))
        {
            query = query.Where(r => r.Name.Contains(filter.SearchTerm) || (r.Description != null && r.Description.Contains(filter.SearchTerm)));
        }

        if (!string.IsNullOrEmpty(filter.StockFilter))
        {
            query = filter.StockFilter switch
            {
                "LowStock" => query.Where(r => (r.StockQuantity ?? 0) > 0 && (r.StockQuantity ?? 0) <= 5),
                "OutOfStock" => query.Where(r => (r.StockQuantity ?? 0) <= 0),
                _ => query
            };
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(r => r.Name)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(r => new RewardDto
            {
                Id = r.Id,
                SystemId = r.SystemId ?? "",
                Name = r.Name,
                Description = r.Description ?? "",
                PointCost = r.PointCost,
                StockQuantity = r.StockQuantity ?? 0,
                IsActive = r.IsActive ?? true
            })
            .ToListAsync();

        return new PagedResult<RewardDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = filter.Page,
            PageSize = filter.PageSize
        };
    }
}
