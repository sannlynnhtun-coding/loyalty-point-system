using LoyaltySystem.Api.Features.Admin;
using static LoyaltySystem.Api.Features.Shared.Queries.AdminQueryProjections;
using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Redemptions;

public partial class RedemptionService
{
    private static Result<bool> ValidateRedemptionStatus(string newStatus, string? reason)
    {
        if (newStatus is not ("Fulfilled" or "Cancelled"))
            return Result<bool>.Failure("invalid_status", "Reward claim can only be marked as Fulfilled or Cancelled.");

        if (newStatus == "Cancelled" && string.IsNullOrWhiteSpace(reason))
            return Result<bool>.Failure("missing_reason", "Cancellation reason is required.");

        return Result<bool>.Success(true);
    }

    private async Task<Result<LoyaltyRedemption>> GetPendingRedemption(
        Guid id,
        string systemId,
        CancellationToken cancellationToken)
    {
        var claim = await dbContext.LoyaltyRedemptions
            .Include(r => r.Account)
            .Include(r => r.Reward)
            .FirstOrDefaultAsync(r => r.Id == id && r.Account != null && r.Account.SystemId == systemId, cancellationToken);

        if (claim is null)
            return Result<LoyaltyRedemption>.Failure("claim_missing", "Reward claim not found.");

        if (!string.Equals(claim.Status, "Pending", StringComparison.OrdinalIgnoreCase))
            return Result<LoyaltyRedemption>.Failure("claim_closed", "Only pending reward claims can be updated.");

        return Result<LoyaltyRedemption>.Success(claim);
    }

    private async Task<Result<int>> GetRedemptionRefund(LoyaltyRedemption claim, CancellationToken cancellationToken)
    {
        if (claim.Account is null || claim.Reward is null)
            return Result<int>.Failure("missing_claim_details", "Cannot cancel this claim because customer or reward information is missing.");

        var referenceId = claim.Id.ToString();
        var debit = await dbContext.LoyaltyLedgers
            .Where(l => l.AccountId == claim.AccountId && l.EventKey == "REDEEM" && l.ReferenceId == referenceId)
            .Select(l => (int?)l.PointDelta)
            .SingleOrDefaultAsync(cancellationToken);

        if (debit is not (< 0 and > int.MinValue))
            return Result<int>.Failure("missing_claim_debit", "Cannot cancel this claim because its original point deduction could not be verified.");

        return Result<int>.Success(-debit.Value);
    }

    private void ApplyRedemptionRefund(LoyaltyRedemption claim, int points, string reason)
    {
        #region Restore the original points and reserved stock

        var account = claim.Account!;
        var reward = claim.Reward!;
        var now = DateTime.UtcNow;

        account.CurrentBalance = (account.CurrentBalance ?? 0) + points;
        account.UpdatedAt = now;
        reward.StockQuantity = (reward.StockQuantity ?? 0) + 1;
        claim.CancelReason = reason.Trim();

        dbContext.LoyaltyLedgers.Add(new LoyaltyLedger
        {
            AccountId = claim.AccountId,
            PointDelta = points,
            EventKey = "REDEEM_CANCELLED",
            ReferenceId = claim.Id.ToString(),
            Description = $"Refunded points for cancelled reward claim: {reward.Name}",
            ExpiryDate = now.AddYears(1),
            RemainingPoints = points
        });

        #endregion
    }
}
