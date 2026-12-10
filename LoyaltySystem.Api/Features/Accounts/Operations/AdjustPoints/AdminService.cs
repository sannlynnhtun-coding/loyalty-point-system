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

namespace LoyaltySystem.Api.Features.Accounts;

public partial class AccountService
{
    public async Task<PointAdjustmentResponse> AdjustPointsAsync(PointAdjustmentRequest request, AdminPrincipalContext actor, string? defaultSystemId = null)
    {
        if (request.Points <= 0)
        {
            throw new InvalidOperationException("Points must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new InvalidOperationException("Reason is required.");
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var systemId = ResolveSystemId(request.SystemId, defaultSystemId);
        if (string.IsNullOrWhiteSpace(systemId))
        {
            throw new InvalidOperationException("Select a system before making manual point adjustments.");
        }
        var account = await FindAccountForAdjustmentAsync(systemId, request.ExternalUserId.Trim());
        if (account == null)
        {
            throw new InvalidOperationException("Customer not found for the selected system.");
        }

        var isDeduct = request.AdjustmentType.Equals("Deduct", StringComparison.OrdinalIgnoreCase);
        if (!isDeduct && !request.AdjustmentType.Equals("Add", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Adjustment type must be Add or Deduct.");
        }

        var previousBalance = account.CurrentBalance ?? 0;
        var delta = isDeduct ? -request.Points : request.Points;
        var newBalance = previousBalance + delta;
        if (newBalance < 0)
        {
            throw new InvalidOperationException("Cannot deduct points below zero balance.");
        }

        if (isDeduct)
        {
            var remainingToDeduct = request.Points;
            var pointLots = await _dbContext.LoyaltyLedgers
                .Where(ledger => ledger.AccountId == account.Id && ledger.RemainingPoints > 0)
                .OrderBy(ledger => ledger.ExpiryDate)
                .ThenBy(ledger => ledger.Id)
                .ToListAsync();

            foreach (var lot in pointLots)
            {
                if (remainingToDeduct == 0)
                {
                    break;
                }

                var available = lot.RemainingPoints ?? 0;
                var consumed = Math.Min(available, remainingToDeduct);
                lot.RemainingPoints = available - consumed;
                remainingToDeduct -= consumed;
            }

            if (remainingToDeduct != 0)
            {
                throw new InvalidOperationException("Point lots do not match the account balance; run reconciliation before deducting points.");
            }
        }

        account.CurrentBalance = newBalance;
        if (!isDeduct)
        {
            account.LifetimePoints = (account.LifetimePoints ?? 0) + request.Points;
        }

        account.UpdatedAt = DateTime.UtcNow;

        var metadata = JsonSerializer.Serialize(new
        {
            reason = request.Reason.Trim(),
            handledBy = actor.Username,
            role = actor.Role
        });

        _dbContext.LoyaltyLedgers.Add(new LoyaltyLedger
        {
            AccountId = account.Id,
            PointDelta = delta,
            EventKey = isDeduct ? "MANUAL_DEDUCT" : "MANUAL_ADD",
            ReferenceId = Guid.NewGuid().ToString("N"),
            Description = $"{(isDeduct ? "Deducted" : "Added")} {request.Points} points manually. Reason: {request.Reason.Trim()}",
            ExpiryDate = !isDeduct ? DateTime.UtcNow.AddYears(1) : null,
            RemainingPoints = !isDeduct ? request.Points : 0,
            Metadata = metadata
        });

        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        return new PointAdjustmentResponse
        {
            AccountId = account.Id,
            ExternalUserId = account.ExternalUserId,
            PreviousBalance = previousBalance,
            NewBalance = newBalance
        };
    }
}
