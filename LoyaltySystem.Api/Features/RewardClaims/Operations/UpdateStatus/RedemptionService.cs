using LoyaltySystem.Api.Features.Admin;
using static LoyaltySystem.Api.Features.Shared.Queries.AdminQueryProjections;
using System.Data;
using LoyaltySystem.Api.Features.Shared;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Redemptions;

public partial class RedemptionService
{
    public async Task<Result<bool>> UpdateRedemptionStatusAsync(
        Guid id,
        string systemId,
        string newStatus,
        string handledBy,
        string? staffNote,
        string? reason,
        CancellationToken cancellationToken)
    {
        #region Validate the action and load the pending claim

        var validation = ValidateRedemptionStatus(newStatus, reason);
        if (validation.Error is { } validationError)
        {
            logger.LogInformation("UpdateRedemptionStatusAsync rejected claim {ClaimId}. Reason: {Reason}", id, validationError.Code);
            return Result<bool>.Failure(validationError);
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var claimResult = await GetPendingRedemption(id, systemId, cancellationToken);
        if (claimResult.Error is { } claimError)
        {
            logger.LogInformation("UpdateRedemptionStatusAsync could not handle claim {ClaimId}. Reason: {Reason}", id, claimError.Code);
            return Result<bool>.Failure(claimError);
        }

        var claim = claimResult.Value;

        #endregion

        #region Refund cancelled claims and record the outcome

        if (newStatus == "Cancelled")
        {
            var refund = await GetRedemptionRefund(claim, cancellationToken);
            if (refund.Error is { } refundError)
            {
                logger.LogWarning("UpdateRedemptionStatusAsync could not refund claim {ClaimId}. Reason: {Reason}", id, refundError.Code);
                return Result<bool>.Failure(refundError);
            }

            ApplyRedemptionRefund(claim, refund.Value, reason!);
            logger.LogInformation("UpdateRedemptionStatusAsync prepared a refund of {Points} for claim {ClaimId}.", refund.Value, id);
        }

        claim.Status = newStatus;
        claim.HandledBy = handledBy;
        claim.HandledAt = DateTime.UtcNow;
        claim.StaffNote = string.IsNullOrWhiteSpace(staffNote) ? null : staffNote.Trim();

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("UpdateRedemptionStatusAsync saved {Status} for claim {ClaimId}.", newStatus, id);

        return Result<bool>.Success(true);

        #endregion
    }
}
