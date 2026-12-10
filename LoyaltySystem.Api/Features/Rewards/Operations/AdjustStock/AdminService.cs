using static LoyaltySystem.Api.Features.Shared.SystemScope.SystemScope;
using LoyaltySystem.Api.Features.Admin;
using static LoyaltySystem.Api.Features.Shared.Queries.AdminQueryProjections;
using System.Data;
using System.Linq.Expressions;
using System.Text.Json;
using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Rewards;

public partial class RewardService
{
    public async Task<RewardStockAdjustmentResponse> AdjustRewardStockAsync(Guid rewardId, RewardStockAdjustmentRequest request, AdminPrincipalContext actor, string? defaultSystemId = null)
    {
        if (request.Quantity <= 0)
        {
            throw new InvalidOperationException("Stock quantity must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new InvalidOperationException("Reason is required.");
        }

        var reward = await _dbContext.LoyaltyRewards.FirstOrDefaultAsync(x => x.Id == rewardId);
        if (reward == null)
        {
            throw new InvalidOperationException("Reward not found.");
        }

        var scopeSystemId = ResolveSystemId(null, defaultSystemId);
        if (!string.IsNullOrWhiteSpace(scopeSystemId) && !string.Equals(reward.SystemId, scopeSystemId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Reward does not belong to the selected system.");
        }

        var previousStock = reward.StockQuantity ?? 0;
        var newStock = previousStock + request.Quantity;
        reward.StockQuantity = newStock;

        _dbContext.RewardStockAdjustments.Add(new RewardStockAdjustment
        {
            RewardId = reward.Id,
            QuantityDelta = request.Quantity,
            Reason = request.Reason.Trim(),
            AdjustedByAdminUserId = actor.UserId,
            AdjustedAt = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync();

        return new RewardStockAdjustmentResponse
        {
            RewardId = reward.Id,
            PreviousStock = previousStock,
            NewStock = newStock
        };
    }
}
