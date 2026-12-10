using System.Text.Json;
using LoyaltySystem.Database.AppDbContextModels;
using LoyaltySystem.Api.Features.Shared;
using Microsoft.EntityFrameworkCore;

namespace LoyaltySystem.Api.Features.EventProcessing;

public partial class LoyaltyEventService
{
    private static Result<bool> ValidateEvent(EventProcessRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ExternalUserId) || string.IsNullOrWhiteSpace(request.EventKey))
            return Result<bool>.Failure("invalid_event", "ExternalUserId and EventKey are required.");

        if (request.EventValue < 0)
            return Result<bool>.Failure("negative_event_value", "EventValue cannot be negative.");

        return Result<bool>.Success(true);
    }

    private async Task<Result<int>> CalculateEventPoints(
        string systemId,
        EventProcessRequest request,
        CancellationToken cancellationToken)
    {
        var rule = await _dbContext.LoyaltyRules
            .FirstOrDefaultAsync(r => r.SystemId == systemId && r.EventKey == request.EventKey && r.Status == "Published", cancellationToken);

        if (rule is null)
            return Result<int>.Failure("rule_missing", $"No active rule found for event {request.EventKey} in system {systemId}");

        var points = rule.CalculationType switch
        {
            "Ratio" => (int)Math.Floor(request.EventValue / (rule.Value == 0 ? 1 : rule.Value)),
            "Flat" => (int)rule.Value,
            _ => 0
        };

        return Result<int>.Success(points);
    }

    private LoyaltyAccount CreateEventAccount(string systemId, EventProcessRequest request)
    {
        var account = new LoyaltyAccount
        {
            SystemId = systemId,
            ExternalUserId = request.ExternalUserId,
            Mobile = request.Mobile,
            Email = request.Email,
            CurrentBalance = 0,
            LifetimePoints = 0,
            Tier = "Bronze"
        };

        _dbContext.LoyaltyAccounts.Add(account);

        return account;
    }

    private void ApplyEventAward(LoyaltyAccount account, EventProcessRequest req, int pointsToAward)
    {
        #region Record the award and update the wallet

        var ledgerEntry = new LoyaltyLedger
        {
            AccountId = account.Id,
            PointDelta = pointsToAward,
            EventKey = req.EventKey,
            ReferenceId = string.IsNullOrEmpty(req.ReferenceId) ? null : req.ReferenceId,
            Description = string.IsNullOrEmpty(req.Description) ? $"Awarded {pointsToAward} points for {req.EventKey}" : req.Description,
            ExpiryDate = DateTime.UtcNow.AddYears(1),
            RemainingPoints = pointsToAward,
            Metadata = req.Metadata != null ? JsonSerializer.Serialize(req.Metadata) : null
        };
        _dbContext.LoyaltyLedgers.Add(ledgerEntry);

        account.CurrentBalance = (account.CurrentBalance ?? 0) + pointsToAward;
        account.LifetimePoints = (account.LifetimePoints ?? 0) + pointsToAward;

        #endregion
    }
}
