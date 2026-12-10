using LoyaltySystem.Api.Features.Admin;
using System.Data;
using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Redemptions;

public interface IRedemptionService
{
    Task<Result<bool>> ClaimRewardAsync(string systemId, RedemptionClaimRequest request, CancellationToken cancellationToken);

    Task<PagedResult<AdminRedemptionDto>> GetPendingRedemptionsPagedAsync(PendingRedemptionSearchFilterDto filter);

    Task<PagedResult<AdminRedemptionDto>> GetRedemptionHistoryAsync(RedemptionSearchFilterDto filter);

    Task<Result<bool>> UpdateRedemptionStatusAsync(
        Guid id,
        string systemId,
        string newStatus,
        string handledBy,
        string? staffNote,
        string? reason,
        CancellationToken cancellationToken);

}

public partial class RedemptionService(
    AppDbContext dbContext,
    ILogger<RedemptionService> logger) : IRedemptionService
{
    public async Task<Result<bool>> ClaimRewardAsync(
        string systemId,
        RedemptionClaimRequest request,
        CancellationToken cancellationToken)
    {
        #region Validate the request and identify the claim

        var validation = ValidateClaim(request);
        if (validation.Error is { } validationError)
        {
            logger.LogInformation("ClaimRewardAsync rejected input. Reason: {Reason}", validationError.Code);
            return Result<bool>.Failure(validationError);
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var account = await dbContext.LoyaltyAccounts
            .FirstOrDefaultAsync(a => a.SystemId == systemId && a.ExternalUserId == request.ExternalUserId, cancellationToken);

        if (account is null)
        {
            logger.LogInformation("ClaimRewardAsync found no customer account.");
            return Result<bool>.Failure("account_missing", "Account not found.");
        }

        var claimId = CreateClaimId(account.Id, validation.Value);
        if (validation.Value is not null)
        {
            var existing = await dbContext.LoyaltyRedemptions
                .FirstOrDefaultAsync(r => r.Id == claimId && r.AccountId == account.Id, cancellationToken);

            if (existing is not null)
            {
                logger.LogInformation("ClaimRewardAsync found existing claim {ClaimId}.", claimId);
                return existing.RewardId == request.RewardId
                    ? Result<bool>.Success(true)
                    : Result<bool>.Failure("reference_conflict", "ReferenceId was already used for a different reward.");
            }
        }

        #endregion

        #region Check eligibility and save the claim

        var eligibility = await CheckClaimEligibility(account, systemId, request.RewardId, cancellationToken);
        if (eligibility.Error is { } eligibilityError)
        {
            logger.LogInformation("ClaimRewardAsync rejected reward {RewardId}. Reason: {Reason}", request.RewardId, eligibilityError.Code);
            return Result<bool>.Failure(eligibilityError);
        }

        var reward = eligibility.Value;
        await ApplyClaimDeduction(account, reward, cancellationToken);
        SaveClaim(account, reward, claimId, request.Notes);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("ClaimRewardAsync saved claim {ClaimId} for {PointCost} points.", claimId, reward.PointCost);

        return Result<bool>.Success(true);

        #endregion
    }
}
