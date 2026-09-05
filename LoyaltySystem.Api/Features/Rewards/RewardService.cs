using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Rewards;

public interface IRewardService
{
    Task<List<RewardDto>> GetActiveRewardsAsync(string systemId);
    
    // CRUD + Pagination
    Task<PagedResult<RewardDto>> GetRewardsAsync(RewardSearchFilterDto filter);
    Task<RewardDto?> GetRewardByIdAsync(Guid id, string systemId);
    Task<RewardDto> CreateRewardAsync(string systemId, CreateRewardDto dto);
    Task<bool> UpdateRewardAsync(Guid id, string systemId, UpdateRewardDto dto);
    Task<bool> DeleteRewardAsync(Guid id, string systemId);
}

public class RewardService : IRewardService
{
    private readonly AppDbContext _dbContext;

    public RewardService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<RewardDto>> GetActiveRewardsAsync(string systemId)
    {
        return await _dbContext.LoyaltyRewards
            .Where(r => r.SystemId == systemId && (r.IsActive ?? true))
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
    }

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

    public async Task<RewardDto?> GetRewardByIdAsync(Guid id, string systemId)
    {
        var reward = await _dbContext.LoyaltyRewards
            .FirstOrDefaultAsync(reward => reward.Id == id && reward.SystemId == systemId);
        if (reward == null) return null;

        return new RewardDto
        {
            Id = reward.Id,
            SystemId = reward.SystemId ?? "",
            Name = reward.Name,
            Description = reward.Description ?? "",
            PointCost = reward.PointCost,
            StockQuantity = reward.StockQuantity ?? 0,
            IsActive = reward.IsActive ?? true
        };
    }

    public async Task<RewardDto> CreateRewardAsync(string systemId, CreateRewardDto dto)
    {
        var newReward = new LoyaltyReward
        {
            Id = Guid.NewGuid(),
            SystemId = systemId,
            Name = dto.Name,
            Description = dto.Description,
            PointCost = dto.PointCost,
            StockQuantity = dto.StockQuantity,
            IsActive = true
        };

        _dbContext.LoyaltyRewards.Add(newReward);
        await _dbContext.SaveChangesAsync();

        return new RewardDto
        {
            Id = newReward.Id,
            SystemId = newReward.SystemId,
            Name = newReward.Name,
            Description = newReward.Description ?? "",
            PointCost = newReward.PointCost,
            StockQuantity = newReward.StockQuantity ?? 0,
            IsActive = true
        };
    }

    public async Task<bool> UpdateRewardAsync(Guid id, string systemId, UpdateRewardDto dto)
    {
        var reward = await _dbContext.LoyaltyRewards
            .FirstOrDefaultAsync(reward => reward.Id == id && reward.SystemId == systemId);
        if (reward == null) return false;

        reward.Name = dto.Name;
        reward.Description = dto.Description;
        reward.PointCost = dto.PointCost;
        reward.StockQuantity = dto.StockQuantity;
        reward.IsActive = dto.IsActive;

        await _dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteRewardAsync(Guid id, string systemId)
    {
        var reward = await _dbContext.LoyaltyRewards
            .FirstOrDefaultAsync(reward => reward.Id == id && reward.SystemId == systemId);
        if (reward == null) return false;

        // Soft delete
        reward.IsActive = false;
        await _dbContext.SaveChangesAsync();
        return true;
    }
}
