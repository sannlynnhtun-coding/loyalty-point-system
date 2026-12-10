using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Rewards;

public partial class RewardService
{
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
