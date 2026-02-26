using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Rewards;

public interface IRewardService
{
    Task<List<RewardDto>> GetActiveRewardsAsync(string systemId);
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
                Name = r.Name,
                Description = r.Description ?? "",
                PointCost = r.PointCost,
                StockQuantity = r.StockQuantity ?? 0
            })
            .ToListAsync();
    }
}
