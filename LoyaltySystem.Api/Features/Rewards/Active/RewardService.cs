using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Rewards;

public partial class RewardService
{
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
}
