using LoyaltySystem.Database.AppDbContextModels;
using Microsoft.EntityFrameworkCore;
using System.Data;
using LoyaltySystem.Api.Features.Shared;

namespace LoyaltySystem.Api.Features.EventProcessing;

public interface ILoyaltyEventService
{
    Task<Result<int>> ProcessEventAsync(string systemId, EventProcessRequest req, CancellationToken cancellationToken);
}

public partial class LoyaltyEventService : ILoyaltyEventService
{
    private readonly AppDbContext _dbContext;

    private readonly ILogger<LoyaltyEventService> _logger;

    public LoyaltyEventService(AppDbContext dbContext, ILogger<LoyaltyEventService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Result<int>> ProcessEventAsync(string systemId, EventProcessRequest req, CancellationToken cancellationToken)
    {
        #region Validate event input

        var validation = ValidateEvent(req);
        if (validation.Error is { } validationError)
        {
            _logger.LogInformation("ProcessEventAsync rejected input. Reason: {Reason}", validationError.Code);
            return Result<int>.Failure(validationError);
        }

        #endregion

        #region Find the account and calculate the award

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var account = await _dbContext.LoyaltyAccounts
            .FirstOrDefaultAsync(a => a.SystemId == systemId && a.ExternalUserId == req.ExternalUserId, cancellationToken);

        if (account is not null && !string.IsNullOrEmpty(req.ReferenceId))
        {
            var alreadyProcessed = await _dbContext.LoyaltyLedgers.AnyAsync(
                l => l.AccountId == account.Id && l.EventKey == req.EventKey && l.ReferenceId == req.ReferenceId,
                cancellationToken);

            if (alreadyProcessed)
            {
                _logger.LogInformation("ProcessEventAsync found an existing entry for account {AccountId}.", account.Id);
                return Result<int>.Success(account.CurrentBalance ?? 0);
            }
        }

        var award = await CalculateEventPoints(systemId, req, cancellationToken);
        if (award.Error is { } awardError)
        {
            _logger.LogInformation("ProcessEventAsync could not award points for system {SystemId}. Reason: {Reason}", systemId, awardError.Code);
            return Result<int>.Failure(awardError);
        }

        var pointsToAward = award.Value;
        if (pointsToAward <= 0)
        {
            _logger.LogInformation("ProcessEventAsync calculated no points for system {SystemId}.", systemId);
            return Result<int>.Success(account?.CurrentBalance ?? 0);
        }

        #endregion

        #region Save the ledger and points balance

        if (account is null)
        {
            account = CreateEventAccount(systemId, req);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        ApplyEventAward(account, req, pointsToAward);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation("ProcessEventAsync awarded {Points} points to account {AccountId}.", pointsToAward, account.Id);

        return Result<int>.Success(account.CurrentBalance ?? 0);

        #endregion
    }
}
