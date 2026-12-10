using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Rewards;

public partial class RewardService
{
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
}
