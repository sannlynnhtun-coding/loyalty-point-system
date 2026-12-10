using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Rewards;

public partial class RewardService
{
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
}
