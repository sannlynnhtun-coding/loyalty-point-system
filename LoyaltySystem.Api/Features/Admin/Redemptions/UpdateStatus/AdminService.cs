using System.Data;
using System.Linq.Expressions;
using System.Text.Json;
using LoyaltySystem.Api.Features.Shared;
using LoyaltySystem.Api.Infrastructure;
using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.Admin;

public partial class AdminService
{
    public async Task<bool> UpdateRedemptionStatusAsync(Guid id, string systemId, string newStatus, string handledBy, string? staffNote, string? reason)
    {
        if (newStatus is not ("Fulfilled" or "Cancelled"))
        {
            throw new InvalidOperationException("Reward claim can only be marked as Fulfilled or Cancelled.");
        }

        if (newStatus == "Cancelled" && string.IsNullOrWhiteSpace(reason))
        {
            throw new InvalidOperationException("Cancellation reason is required.");
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var claim = await _dbContext.LoyaltyRedemptions
            .Include(r => r.Account)
            .Include(r => r.Reward)
            .FirstOrDefaultAsync(r => r.Id == id && r.Account != null && r.Account.SystemId == systemId);

        if (claim == null)
        {
            return false;
        }

        if (!string.Equals(claim.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Only pending reward claims can be updated.");
        }

        if (newStatus == "Cancelled")
        {
            if (claim.Account == null || claim.Reward == null)
            {
                throw new InvalidOperationException("Cannot cancel this claim because customer or reward information is missing.");
            }

            claim.Account.CurrentBalance = (claim.Account.CurrentBalance ?? 0) + claim.Reward.PointCost;
            claim.Account.UpdatedAt = DateTime.UtcNow;
            claim.Reward.StockQuantity = (claim.Reward.StockQuantity ?? 0) + 1;

            _dbContext.LoyaltyLedgers.Add(new LoyaltyLedger
            {
                AccountId = claim.Account.Id,
                PointDelta = claim.Reward.PointCost,
                EventKey = "REDEEM_CANCELLED",
                ReferenceId = claim.Id.ToString(),
                Description = $"Refunded points for cancelled reward claim: {claim.Reward.Name}",
                ExpiryDate = DateTime.UtcNow.AddYears(1),
                RemainingPoints = claim.Reward.PointCost
            });

            claim.CancelReason = reason?.Trim();
        }

        claim.Status = newStatus;
        claim.HandledBy = handledBy;
        claim.HandledAt = DateTime.UtcNow;
        claim.StaffNote = string.IsNullOrWhiteSpace(staffNote) ? null : staffNote.Trim();

        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        return true;
    }
}
