using System.Security.Cryptography;
using System.Text;
using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Redemptions;

public partial class RedemptionService
{
    private static Result<string?> ValidateClaim(RedemptionClaimRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ExternalUserId) || request.RewardId == Guid.Empty)
            return Result<string?>.Failure("invalid_claim", "ExternalUserId and RewardId are required.");

        var reference = request.ReferenceId?.Trim();
        if (reference is { Length: 0 or > 100 })
            return Result<string?>.Failure("invalid_reference", "ReferenceId must be between 1 and 100 characters.");

        return Result<string?>.Success(reference);
    }

    private static Guid CreateClaimId(Guid accountId, string? reference)
    {
        if (reference is null)
            return Guid.NewGuid();

        // The existing claim primary key also enforces uniqueness across concurrent retries.
        var input = FormattableString.Invariant($"loyalty-reward-claim:{accountId}:{reference}");
        var digest = SHA256.HashData(Encoding.UTF8.GetBytes(input));

        return new Guid(digest.AsSpan(0, 16));
    }

    private async Task<Result<LoyaltyReward>> CheckClaimEligibility(
        LoyaltyAccount account,
        string systemId,
        Guid rewardId,
        CancellationToken cancellationToken)
    {
        var reward = await dbContext.LoyaltyRewards
            .FirstOrDefaultAsync(r => r.Id == rewardId && r.SystemId == systemId && (r.IsActive ?? true), cancellationToken);

        if (reward is null)
            return Result<LoyaltyReward>.Failure("reward_missing", "Reward not found or inactive.");

        if ((reward.StockQuantity ?? 0) <= 0)
            return Result<LoyaltyReward>.Failure("no_stock", "Reward is out of stock.");

        if ((account.CurrentBalance ?? 0) < reward.PointCost)
            return Result<LoyaltyReward>.Failure("insufficient_balance", "Insufficient balance.");

        return Result<LoyaltyReward>.Success(reward);
    }

    private async Task ApplyClaimDeduction(
        LoyaltyAccount account,
        LoyaltyReward reward,
        CancellationToken cancellationToken)
    {
        #region Consume points and reserve stock

        // Deduct Points via FIFO
        int pointsToDeduct = reward.PointCost;

        var positiveLedgers = await dbContext.LoyaltyLedgers
            .Where(l => l.AccountId == account.Id && l.RemainingPoints > 0)
            .OrderBy(l => l.ExpiryDate)
            .ToListAsync(cancellationToken);

        foreach (var pl in positiveLedgers)
        {
            if (pointsToDeduct <= 0)
                break;

            if (pl.RemainingPoints <= pointsToDeduct)
            {
                pointsToDeduct -= pl.RemainingPoints.Value;
                pl.RemainingPoints = 0;
            }
            else
            {
                pl.RemainingPoints -= pointsToDeduct;
                pointsToDeduct = 0;
            }
        }

        account.CurrentBalance -= reward.PointCost;
        reward.StockQuantity = (reward.StockQuantity ?? 0) - 1;

        #endregion
    }

    private void SaveClaim(LoyaltyAccount account, LoyaltyReward reward, Guid claimId, string? notes)
    {
        dbContext.LoyaltyRedemptions.Add(new LoyaltyRedemption
        {
            Id = claimId,
            AccountId = account.Id,
            RewardId = reward.Id,
            Status = "Pending",
            Notes = notes
        });

        dbContext.LoyaltyLedgers.Add(new LoyaltyLedger
        {
            AccountId = account.Id,
            PointDelta = -reward.PointCost,
            EventKey = "REDEEM",
            ReferenceId = claimId.ToString(),
            Description = $"Exchanged points for {reward.Name}"
        });
    }
}
