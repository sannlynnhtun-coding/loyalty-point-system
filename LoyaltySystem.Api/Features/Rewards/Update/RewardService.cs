using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Rewards;

public partial class RewardService
{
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
}
